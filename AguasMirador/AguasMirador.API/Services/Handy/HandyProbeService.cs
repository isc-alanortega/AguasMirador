using System.Globalization;
using System.Text;
using System.Text.Json;

using EngramaCoreStandar.Results;

using AguasMirador.API.EngramaLevels.Infrastructure.Entity;
using AguasMirador.API.EngramaLevels.Infrastructure.Interfaces;
using AguasMirador.Share.Objects.HandySync;

namespace AguasMirador.API.Services.Handy;

/// <summary>
/// Ejecuta el probe exhaustivo de TODOS los GET Handy v2 y persiste resultados en TAMIA.
/// </summary>
public sealed class HandyProbeService
{
	private readonly HandyApiClient _handy;
	private readonly IHandySyncRepository _repo;
	private readonly ILogger<HandyProbeService> _logger;
	private readonly IWebHostEnvironment _env;

	/// <summary>Construye el servicio de probe.</summary>
	public HandyProbeService(
		HandyApiClient handy,
		IHandySyncRepository repo,
		ILogger<HandyProbeService> logger,
		IWebHostEnvironment env)
	{
		_handy = handy;
		_repo = repo;
		_logger = logger;
		_env = env;
	}

	/// <summary>
	/// Invoca el catálogo completo de GET, guarda cada resultado y escribe la matriz Markdown.
	/// </summary>
	public async Task<Response<HandyProbeRunSummary>> RunAllAsync(int iIdEmpresa, CancellationToken ct)
	{
		var empresa = iIdEmpresa <= 0 ? 1 : iIdEmpresa;
		var tokenCfg = await _repo.spGetCfgParametro(new spGetCfgParametro.Request
		{
			iIdEmpresa = empresa,
			vchClave = "HANDY_BEARER_TOKEN"
		});
		var token = HandyApiClient.NormalizeBearerToken(tokenCfg.vchValor);
		if (string.IsNullOrWhiteSpace(token))
		{
			return Response<HandyProbeRunSummary>.BadResult("Configure el API Key de Handy antes del probe.", new());
		}

		var baseUrlCfg = await _repo.spGetCfgParametro(new spGetCfgParametro.Request
		{
			iIdEmpresa = empresa,
			vchClave = "HANDY_BASE_URL"
		});
		var baseUrl = string.IsNullOrWhiteSpace(baseUrlCfg.vchValor)
			? "https://hub.handy.la/api/v2"
			: baseUrlCfg.vchValor.Trim();

		var start = await _repo.spSaveHandyProbeRunStart(new spSaveHandyProbeRunStart.Request { iIdEmpresa = empresa });
		if (!start.bResult || start.iIdHandyProbeRun <= 0)
		{
			return Response<HandyProbeRunSummary>.BadResult(
				"No se pudo iniciar HandyProbeRun. ¿Aplicaste database/10_handy_probe.sql? " + start.vchMessage,
				new());
		}

		var runId = start.iIdHandyProbeRun;
		var ok = 0;
		var conDatos = 0;
		var err = 0;
		var context = new ProbeContext();

		try
		{
			// 1) Listas/simples primero (recolectan ids)
			foreach (var ep in HandyEndpointCatalog.All.Where(e =>
				e.Kind is HandyProbeKind.List or HandyProbeKind.Simple))
			{
				ct.ThrowIfCancellationRequested();
				var result = await ProbeOneAsync(baseUrl, token, ep, context, ct);
				await PersistAsync(runId, ep, result);
				Tally(result, ref ok, ref conDatos, ref err);
				HarvestIds(ep, result, context);
			}

			// 2) Anidados con ids descubiertos
			foreach (var ep in HandyEndpointCatalog.All.Where(e =>
				e.Kind is not HandyProbeKind.List and not HandyProbeKind.Simple))
			{
				ct.ThrowIfCancellationRequested();
				var paths = ExpandNested(ep, context);
				if (paths.Count == 0)
				{
					await PersistAsync(runId, ep, new HandyProbeHttpResult
					{
						StatusCode = 0,
						Error = "Sin id padre en el tenant para resolver este endpoint.",
						Url = ep.PathTemplate
					});
					err++;
					continue;
				}

				foreach (var path in paths.Take(3))
				{
					var cloned = new HandyProbeEndpoint
					{
						Grupo = ep.Grupo,
						PathTemplate = path,
						ArrayProperty = ep.ArrayProperty,
						UseDateWindow = ep.UseDateWindow,
						Kind = HandyProbeKind.Simple
					};
					var result = await ProbeOneAsync(baseUrl, token, cloned, context, ct);
					await PersistAsync(runId, cloned, result);
					Tally(result, ref ok, ref conDatos, ref err);
				}
			}

			await _repo.spSaveHandyProbeRunEnd(new spSaveHandyProbeRunEnd.Request
			{
				iIdHandyProbeRun = runId,
				iEndpointsOk = ok,
				iEndpointsConDatos = conDatos,
				iEndpointsError = err,
				vchEstado = "Done",
				vchMessage = $"OK={ok} conDatos={conDatos} error={err}"
			});

			var matrizPath = await WriteMatrizAsync(runId, empresa, ct);

			return new Response<HandyProbeRunSummary>
			{
				IsSuccess = true,
				Message = $"Probe terminado. {ok} OK, {conDatos} con datos, {err} error.",
				Data = new HandyProbeRunSummary
				{
					iIdHandyProbeRun = runId,
					iEndpointsOk = ok,
					iEndpointsConDatos = conDatos,
					iEndpointsError = err,
					vchMatrizPath = matrizPath
				}
			};
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "Probe Handy falló");
			await _repo.spSaveHandyProbeRunEnd(new spSaveHandyProbeRunEnd.Request
			{
				iIdHandyProbeRun = runId,
				iEndpointsOk = ok,
				iEndpointsConDatos = conDatos,
				iEndpointsError = err,
				vchEstado = "Failed",
				vchMessage = ex.Message
			});
			return Response<HandyProbeRunSummary>.BadResult(ex.Message, new HandyProbeRunSummary { iIdHandyProbeRun = runId });
		}
	}

	private async Task<HandyProbeHttpResult> ProbeOneAsync(
		string baseUrl,
		string token,
		HandyProbeEndpoint ep,
		ProbeContext ctx,
		CancellationToken ct)
	{
		var query = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
		{
			["page"] = "1",
			["max"] = "50",
			["enabled"] = "true"
		};

		if (ep.UseDateWindow)
		{
			var end = DateTime.Now;
			var start = end.AddDays(-30);
			query["start"] = HandyApiClient.FormatHandyDate(start);
			query["end"] = HandyApiClient.FormatHandyDate(end);
			query["filterWithDate"] = "dateCreated";
		}

		// distanceTravelled: máx 7 días
		if (ep.PathTemplate.Contains("distanceTravelled", StringComparison.OrdinalIgnoreCase))
		{
			var end = DateTime.Now;
			var start = end.AddDays(-6);
			query["start"] = HandyApiClient.FormatHandyDate(start);
			query["end"] = HandyApiClient.FormatHandyDate(end);
		}

		_logger.LogInformation("Handy probe GET {Path}", ep.PathTemplate);
		return await _handy.ProbeGetAsync(baseUrl, token, ep.PathTemplate, ep.ArrayProperty, query, ct);
	}

	private async Task PersistAsync(long runId, HandyProbeEndpoint ep, HandyProbeHttpResult result)
	{
		await _repo.spSaveHandyProbeResult(new spSaveHandyProbeResult.Request
		{
			iIdHandyProbeRun = runId,
			vchGrupo = ep.Grupo,
			vchEndpoint = string.IsNullOrWhiteSpace(result.Url) ? ep.PathTemplate : result.Url,
			vchMetodo = "GET",
			iHttpStatus = result.StatusCode,
			iFilas = result.RowCount,
			bTieneDatos = result.HasData,
			vchError = result.Error ?? string.Empty,
			nvchSampleJson = result.SampleJson ?? string.Empty,
			vchCamposPoblados = result.PopulatedFields ?? string.Empty
		});
	}

	private static void Tally(HandyProbeHttpResult result, ref int ok, ref int conDatos, ref int err)
	{
		if (result.StatusCode is >= 200 and < 300)
		{
			ok++;
			if (result.HasData) conDatos++;
		}
		else
		{
			err++;
		}
	}

	private static void HarvestIds(HandyProbeEndpoint ep, HandyProbeHttpResult result, ProbeContext ctx)
	{
		if (!result.HasData || string.IsNullOrWhiteSpace(result.SampleJson))
		{
			return;
		}

		try
		{
			using var doc = JsonDocument.Parse(result.SampleJson);
			var root = doc.RootElement;
			IEnumerable<JsonElement> items = root.ValueKind == JsonValueKind.Array
				? root.EnumerateArray()
				: Enumerable.Empty<JsonElement>();

			foreach (var item in items.Take(5))
			{
				var id = ReadId(item);
				if (ep.PathTemplate.Equals("user", StringComparison.OrdinalIgnoreCase) && id > 0)
				{
					ctx.UserIds.Add(id);
				}

				if (ep.PathTemplate.Equals("customer", StringComparison.OrdinalIgnoreCase))
				{
					var c = ReadCode(item);
					if (!string.IsNullOrWhiteSpace(c)) ctx.CustomerCodes.Add(c);
				}

				if (ep.PathTemplate.Equals("product", StringComparison.OrdinalIgnoreCase))
				{
					var c = ReadCode(item);
					if (!string.IsNullOrWhiteSpace(c)) ctx.ProductCodes.Add(c);
				}

				if (ep.PathTemplate.Equals("salesOrder", StringComparison.OrdinalIgnoreCase) && id > 0)
				{
					ctx.SalesOrderIds.Add(id);
				}

				if (ep.PathTemplate.Equals("priceList", StringComparison.OrdinalIgnoreCase))
				{
					var c = ReadCode(item);
					if (!string.IsNullOrWhiteSpace(c)) ctx.PriceListCodes.Add(c);
				}
			}
		}
		catch
		{
			// sample incompleto: no bloquear probe
		}
	}

	private static List<string> ExpandNested(HandyProbeEndpoint ep, ProbeContext ctx)
	{
		var paths = new List<string>();
		switch (ep.Kind)
		{
			case HandyProbeKind.NeedsUserId:
				foreach (var id in ctx.UserIds.Take(3))
				{
					paths.Add(ep.PathTemplate.Replace("{userId}", id.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal));
				}
				break;
			case HandyProbeKind.NeedsCustomerCode:
				foreach (var code in ctx.CustomerCodes.Take(3))
				{
					paths.Add(ep.PathTemplate.Replace("{customerCode}", Uri.EscapeDataString(code), StringComparison.Ordinal));
				}
				break;
			case HandyProbeKind.NeedsSalesOrderId:
				foreach (var id in ctx.SalesOrderIds.Take(3))
				{
					paths.Add(ep.PathTemplate.Replace("{salesOrderId}", id.ToString(CultureInfo.InvariantCulture), StringComparison.Ordinal));
				}
				break;
			case HandyProbeKind.NeedsPriceListCode:
				foreach (var code in ctx.PriceListCodes.Take(3))
				{
					paths.Add(ep.PathTemplate.Replace("{priceListCode}", Uri.EscapeDataString(code), StringComparison.Ordinal));
				}
				break;
			case HandyProbeKind.NeedsProductCode:
				foreach (var code in ctx.ProductCodes.Take(3))
				{
					paths.Add(ep.PathTemplate.Replace("{productCode}", Uri.EscapeDataString(code), StringComparison.Ordinal));
				}
				break;
		}

		return paths;
	}

	private async Task<string> WriteMatrizAsync(long runId, int empresa, CancellationToken ct)
	{
		var rows = (await _repo.spGetHandyProbeLastRun(new spGetHandyProbeLastRun.Request { iIdEmpresa = empresa })).ToList();
		var sb = new StringBuilder();
		sb.AppendLine("# Matriz probe Handy — El Mirador");
		sb.AppendLine();
		sb.AppendLine($"- **Run:** `{runId}`");
		sb.AppendLine($"- **Fecha UTC:** {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}");
		sb.AppendLine($"- **Endpoints en catálogo:** {HandyEndpointCatalog.All.Count}");
		sb.AppendLine();
		sb.AppendLine("| Grupo | Endpoint | HTTP | Filas | Datos | Campos poblados | Error |");
		sb.AppendLine("|-------|----------|------|------:|:-----:|-----------------|-------|");

		foreach (var r in rows.Where(x => x.vchTipoRegistro == "RESULT").OrderBy(x => x.vchGrupo).ThenBy(x => x.vchEndpoint))
		{
			var ep = (r.vchEndpoint ?? string.Empty).Replace("|", "/", StringComparison.Ordinal);
			var err = (r.vchError ?? string.Empty).Replace("|", "/", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal);
			if (err.Length > 80) err = err[..80] + "…";
			var campos = (r.vchCamposPoblados ?? string.Empty).Replace("|", ",", StringComparison.Ordinal);
			if (campos.Length > 60) campos = campos[..60] + "…";
			sb.AppendLine($"| {r.vchGrupo} | `{ep}` | {r.iHttpStatus} | {r.iFilas} | {(r.bTieneDatos ? "sí" : "no")} | {campos} | {err} |");
		}

		var dir = Path.Combine(_env.ContentRootPath, "..", "..", "docs", "agentes");
		dir = Path.GetFullPath(dir);
		Directory.CreateDirectory(dir);
		var path = Path.Combine(dir, "handy-probe-matriz.md");
		await File.WriteAllTextAsync(path, sb.ToString(), ct);
		return path;
	}

	private static long ReadId(JsonElement item)
	{
		if (!item.TryGetProperty("id", out var idEl)) return 0;
		if (idEl.ValueKind == JsonValueKind.Number && idEl.TryGetInt64(out var n)) return n;
		if (idEl.ValueKind == JsonValueKind.String && long.TryParse(idEl.GetString(), out var s)) return s;
		return 0;
	}

	private static string ReadCode(JsonElement item)
	{
		if (!item.TryGetProperty("code", out var code) || code.ValueKind != JsonValueKind.String)
		{
			return string.Empty;
		}

		return code.GetString()?.Trim() ?? string.Empty;
	}

	private sealed class ProbeContext
	{
		public HashSet<long> UserIds { get; } = new();
		public HashSet<string> CustomerCodes { get; } = new(StringComparer.OrdinalIgnoreCase);
		public HashSet<string> ProductCodes { get; } = new(StringComparer.OrdinalIgnoreCase);
		public HashSet<long> SalesOrderIds { get; } = new();
		public HashSet<string> PriceListCodes { get; } = new(StringComparer.OrdinalIgnoreCase);
	}
}

/// <summary>Resumen de un probe Handy.</summary>
public sealed class HandyProbeRunSummary
{
	public long iIdHandyProbeRun { get; set; }
	public int iEndpointsOk { get; set; }
	public int iEndpointsConDatos { get; set; }
	public int iEndpointsError { get; set; }
	public string vchMatrizPath { get; set; } = string.Empty;
}
