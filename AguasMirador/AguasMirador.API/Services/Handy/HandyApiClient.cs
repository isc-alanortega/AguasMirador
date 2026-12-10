using System.ComponentModel;
using System.Globalization;
using System.Net;
using System.Text.Json;

namespace AguasMirador.API.Services.Handy;

/// <summary>
/// Error HTTP de la API Handy (404 sin format=json, 401 token, etc.).
/// </summary>
public sealed class HandyApiException : Exception
{
	/// <summary>Código HTTP de la respuesta.</summary>
	public int StatusCode { get; }

	/// <summary>URL que falló.</summary>
	public string Url { get; }

	/// <summary>Crea la excepción con status, URL y cuerpo recortado.</summary>
	public HandyApiException(int statusCode, string url, string body)
		: base($"Handy HTTP {statusCode} en {url}: {TrimBody(body)}")
	{
		StatusCode = statusCode;
		Url = url;
	}

	private static string TrimBody(string body)
	{
		if (string.IsNullOrWhiteSpace(body)) return "(sin cuerpo)";
		body = body.Trim();
		return body.Length <= 400 ? body : body[..400] + "…";
	}
}

/// <summary>
/// Cliente HTTP para Handy REST API v2 (Bearer + <c>format=json</c> + paginación + rate limit 429).
/// </summary>
public sealed class HandyApiClient
{
	private static readonly JsonSerializerOptions JsonOptions = new()
	{
		PropertyNameCaseInsensitive = true
	};

	private readonly IHttpClientFactory _httpClientFactory;
	private readonly ILogger<HandyApiClient> _logger;

	/// <summary>Nombre del HttpClient tipado en DI.</summary>
	public const string HttpClientName = "HandyApi";

	/// <summary>
	/// Inicializa el cliente con factory e logger.
	/// </summary>
	public HandyApiClient(IHttpClientFactory httpClientFactory, ILogger<HandyApiClient> logger)
	{
		_httpClientFactory = httpClientFactory;
		_logger = logger;
	}

	/// <summary>
	/// Quita el prefijo <c>Bearer </c> si el usuario lo pegó en la API key (evita Authorization doble).
	/// </summary>
	public static string NormalizeBearerToken(string? raw)
	{
		var t = (raw ?? string.Empty).Trim();
		if (t.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
		{
			t = t["Bearer ".Length..].Trim();
		}

		return t;
	}

	/// <summary>
	/// Descarga páginas de un recurso Handy y devuelve los elementos del arreglo raíz.
	/// Siempre agrega <c>format=json</c> (requerido en hub.handy.la; sin él responde 404).
	/// </summary>
	/// <param name="maxPages">Tope de páginas (SAT/catalogos enormes: usar 1).</param>
	/// <exception cref="HandyApiException">Si Handy responde distinto de 2xx (tras reintentos 429).</exception>
	public async Task<IReadOnlyList<JsonElement>> FetchAllAsync(
		string baseUrl,
		string bearerToken,
		string relativePath,
		string arrayPropertyName,
		IDictionary<string, string?>? query,
		CancellationToken ct,
		int maxPages = int.MaxValue)
	{
		var token = NormalizeBearerToken(bearerToken);
		if (string.IsNullOrWhiteSpace(token))
		{
			throw new HandyApiException(401, relativePath, "Token Handy vacío.");
		}

		var items = new List<JsonElement>();
		var root = baseUrl.TrimEnd('/');
		// Preferir path sin .json: format=json funciona en todos los recursos (route.json da 404).
		var url = BuildUrl($"{root}/{relativePath.TrimStart('/')}", WithFormatJson(query));
		var pages = 0;

		while (!string.IsNullOrWhiteSpace(url) && pages < Math.Max(1, maxPages))
		{
			ct.ThrowIfCancellationRequested();
			pages++;
			using var doc = await GetJsonDocumentAsync(url, token, ct);

			var rootEl = doc.RootElement;
			if (rootEl.TryGetProperty(arrayPropertyName, out var arr) && arr.ValueKind == JsonValueKind.Array)
			{
				foreach (var el in arr.EnumerateArray())
				{
					items.Add(el.Clone());
				}
			}
			else
			{
				// Detección flexible si el plural no coincide
				foreach (var prop in rootEl.EnumerateObject())
				{
					if (prop.Value.ValueKind == JsonValueKind.Array
						&& !string.Equals(prop.Name, "pagination", StringComparison.OrdinalIgnoreCase))
					{
						foreach (var el in prop.Value.EnumerateArray())
						{
							items.Add(el.Clone());
						}

						break;
					}
				}
			}

			url = null;
			if (pages >= maxPages)
			{
				break;
			}

			if (rootEl.TryGetProperty("pagination", out var pagination)
				&& pagination.TryGetProperty("nextPage", out var next)
				&& next.ValueKind == JsonValueKind.String)
			{
				var nextUrl = next.GetString();
				if (!string.IsNullOrWhiteSpace(nextUrl))
				{
					url = EnsureFormatJsonOnUrl(nextUrl);
				}
			}
		}

		return items;
	}

	/// <summary>Formatea fecha Handy <c>dd/MM/yyyy HH:mm:ss</c>.</summary>
	public static string FormatHandyDate(DateTime utcOrLocal) =>
		utcOrLocal.ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture);

	/// <summary>
	/// GET de una sola página para probe: no lanza; devuelve status, filas y sample JSON.
	/// </summary>
	public async Task<HandyProbeHttpResult> ProbeGetAsync(
		string baseUrl,
		string bearerToken,
		string relativePath,
		string arrayPropertyName,
		IDictionary<string, string?>? query,
		CancellationToken ct)
	{
		var token = NormalizeBearerToken(bearerToken);
		var root = baseUrl.TrimEnd('/');
		var url = BuildUrl($"{root}/{relativePath.TrimStart('/')}", WithFormatJson(query));
		const int maxRetries = 3;

		for (var attempt = 0; attempt < maxRetries; attempt++)
		{
			var client = _httpClientFactory.CreateClient(HttpClientName);
			using var request = new HttpRequestMessage(HttpMethod.Get, url);
			request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
			request.Headers.Accept.ParseAdd("application/json");

			HttpResponseMessage response;
			try
			{
				response = await client.SendAsync(request, ct);
			}
			catch (Exception ex)
			{
				return new HandyProbeHttpResult
				{
					Url = url,
					StatusCode = 0,
					Error = ex.Message
				};
			}

			if (response.StatusCode == (HttpStatusCode)429)
			{
				_logger.LogWarning("Handy probe 429; wait 60s ({Attempt})", attempt + 1);
				await Task.Delay(TimeSpan.FromSeconds(60), ct);
				continue;
			}

			var body = await response.Content.ReadAsStringAsync(ct);
			if (!response.IsSuccessStatusCode)
			{
				return new HandyProbeHttpResult
				{
					Url = url,
					StatusCode = (int)response.StatusCode,
					Error = body.Length > 500 ? body[..500] : body
				};
			}

			try
			{
				using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(body) ? "{}" : body);
				var (filas, sample, campos) = ExtractProbePayload(doc.RootElement, arrayPropertyName);
				return new HandyProbeHttpResult
				{
					Url = url,
					StatusCode = (int)response.StatusCode,
					RowCount = filas,
					SampleJson = sample,
					PopulatedFields = campos
				};
			}
			catch (Exception ex)
			{
				return new HandyProbeHttpResult
				{
					Url = url,
					StatusCode = (int)response.StatusCode,
					Error = "JSON inválido: " + ex.Message,
					SampleJson = body.Length > 2000 ? body[..2000] : body
				};
			}
		}

		return new HandyProbeHttpResult { Url = url, StatusCode = 429, Error = "Rate limit agotó reintentos." };
	}

	private static (int filas, string sample, string campos) ExtractProbePayload(JsonElement root, string arrayPropertyName)
	{
		JsonElement? array = null;
		if (!string.IsNullOrWhiteSpace(arrayPropertyName)
			&& root.TryGetProperty(arrayPropertyName, out var named)
			&& named.ValueKind == JsonValueKind.Array)
		{
			array = named;
		}
		else if (root.ValueKind == JsonValueKind.Array)
		{
			array = root;
		}
		else
		{
			foreach (var prop in root.EnumerateObject())
			{
				if (prop.Value.ValueKind == JsonValueKind.Array
					&& !string.Equals(prop.Name, "pagination", StringComparison.OrdinalIgnoreCase))
				{
					array = prop.Value;
					break;
				}
			}
		}

		if (array.HasValue)
		{
			var items = array.Value.EnumerateArray().Take(3).Select(e => e.Clone()).ToList();
			var filas = array.Value.GetArrayLength();
			// Mantener JSON válido (sin “…”); reducir ítems si excede el tope.
			var sample = SerializeSampleUnderLimit(items, 8000);
			var campos = items.Count == 0 ? string.Empty : CollectPopulatedFields(items[0]);
			return (filas, sample, Truncate(campos, 2000));
		}

		// Objeto único (summary, company, reconciliation…)
		var objSample = root.GetRawText();
		if (objSample.Length > 8000)
		{
			objSample = "{\"truncated\":true}";
		}

		var hasData = root.ValueKind == JsonValueKind.Object
			&& root.EnumerateObject().Any(p => p.Value.ValueKind is not JsonValueKind.Null and not JsonValueKind.Undefined);
		return (hasData ? 1 : 0, objSample, CollectPopulatedFields(root));
	}

	/// <summary>Serializa hasta N elementos sin cortar a mitad (JSON parseable para harvest de ids).</summary>
	private static string SerializeSampleUnderLimit(List<JsonElement> items, int maxLen)
	{
		if (items.Count == 0)
		{
			return "[]";
		}

		for (var take = items.Count; take >= 1; take--)
		{
			var slice = items.Take(take).ToList();
			var sample = JsonSerializer.Serialize(slice);
			if (sample.Length <= maxLen)
			{
				return sample;
			}
		}

		return "[]";
	}

	private static string CollectPopulatedFields(JsonElement el)
	{
		if (el.ValueKind != JsonValueKind.Object)
		{
			return string.Empty;
		}

		var names = new List<string>();
		foreach (var p in el.EnumerateObject())
		{
			if (p.Value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
			{
				continue;
			}

			if (p.Value.ValueKind == JsonValueKind.String && string.IsNullOrWhiteSpace(p.Value.GetString()))
			{
				continue;
			}

			if (p.Value.ValueKind == JsonValueKind.Array && p.Value.GetArrayLength() == 0)
			{
				continue;
			}

			names.Add(p.Name);
		}

		return string.Join(",", names.Take(80));
	}

	private static string Truncate(string s, int max) =>
		string.IsNullOrEmpty(s) || s.Length <= max ? s : s[..max] + "…";

	private async Task<JsonDocument> GetJsonDocumentAsync(string url, string bearerToken, CancellationToken ct)
	{
		// Reintentos: 429 (rate limit) y cortes TLS/IO transitorios (p. ej. page mid-stream).
		const int maxRetries = 5;
		Exception? lastEx = null;

		for (var attempt = 0; attempt < maxRetries; attempt++)
		{
			var client = _httpClientFactory.CreateClient(HttpClientName);
			using var request = new HttpRequestMessage(HttpMethod.Get, url);
			request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", bearerToken);
			request.Headers.Accept.ParseAdd("application/json");

			HttpResponseMessage? response = null;
			try
			{
				// Headers primero: si el body corta a mitad (SSL decrypt), se reintenta la página.
				response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);

				if (response.StatusCode == (HttpStatusCode)429)
				{
					response.Dispose();
					_logger.LogWarning("Handy rate limit 429; waiting 60s (attempt {Attempt})", attempt + 1);
					await Task.Delay(TimeSpan.FromSeconds(60), ct);
					continue;
				}

				var body = await response.Content.ReadAsStringAsync(ct);
				if (!response.IsSuccessStatusCode)
				{
					_logger.LogError("Handy {Status} on {Url}: {Body}", (int)response.StatusCode, url, body);
					throw new HandyApiException((int)response.StatusCode, url, body);
				}

				return JsonDocument.Parse(string.IsNullOrWhiteSpace(body) ? "{}" : body);
			}
			catch (HandyApiException)
			{
				throw;
			}
			catch (Exception ex) when (IsTransientHandyTransportError(ex) && attempt < maxRetries - 1)
			{
				lastEx = ex;
				_logger.LogWarning(ex,
					"Handy transporte transitorio en {Url} (intento {Attempt}/{Max}); reintento…",
					url, attempt + 1, maxRetries);
				await Task.Delay(TimeSpan.FromSeconds(2 * (attempt + 1)), ct);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Handy HTTP error calling {Url}", url);
				throw new HandyApiException(0, url, ex.Message);
			}
			finally
			{
				response?.Dispose();
			}
		}

		throw new HandyApiException(0, url, lastEx?.Message ?? "Rate/transporte Handy agotó reintentos.");
	}

	/// <summary>SSL mid-stream / reset / timeout: reintentar la misma página.</summary>
	private static bool IsTransientHandyTransportError(Exception ex)
	{
		for (var e = ex; e is not null; e = e.InnerException!)
		{
			if (e is IOException or HttpRequestException or TimeoutException)
			{
				return true;
			}

			if (e is Win32Exception win && (uint)win.NativeErrorCode is 0x80090330 or 0x80090327)
			{
				return true; // decrypt / message altered
			}
		}

		var msg = ex.Message ?? string.Empty;
		return msg.Contains("decrypt", StringComparison.OrdinalIgnoreCase)
			|| msg.Contains("copying content", StringComparison.OrdinalIgnoreCase)
			|| msg.Contains("transport", StringComparison.OrdinalIgnoreCase);
	}

	private static Dictionary<string, string?> WithFormatJson(IDictionary<string, string?>? query)
	{
		var dict = query is null
			? new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
			: new Dictionary<string, string?>(query, StringComparer.OrdinalIgnoreCase);
		dict["format"] = "json";
		return dict;
	}

	private static string EnsureFormatJsonOnUrl(string url)
	{
		if (url.Contains("format=", StringComparison.OrdinalIgnoreCase))
		{
			return url;
		}

		return url.Contains('?', StringComparison.Ordinal)
			? url + "&format=json"
			: url + "?format=json";
	}

	private static string BuildUrl(string path, IDictionary<string, string?> query)
	{
		var parts = query
			.Where(kv => !string.IsNullOrWhiteSpace(kv.Value))
			.Select(kv => $"{Uri.EscapeDataString(kv.Key)}={Uri.EscapeDataString(kv.Value!)}");
		return path + "?" + string.Join("&", parts);
	}
}
