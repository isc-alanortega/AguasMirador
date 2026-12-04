using System.Globalization;
using System.Text;
using System.Text.Json;

using EngramaCoreStandar.Results;

using AguasMirador.API.EngramaLevels.Infrastructure.Entity;
using AguasMirador.API.EngramaLevels.Infrastructure.Interfaces;
using AguasMirador.Share.DtoModels.HandySync;
using AguasMirador.Share.Objects.HandySync;

namespace AguasMirador.API.Services.Handy;

/// <summary>
/// Orquesta polling Handy v2 → upserts AMIA (maestros + pedidos + cobranza + visitas + rutas).
/// </summary>
public sealed class HandySyncOrchestrator : IHandySyncOrchestrator
{
	private readonly IHandySyncRepository _repo;
	private readonly IDashboardInteligenciaRepository _dashboardRepo;
	private readonly HandyApiClient _handy;
	private readonly HandySyncLock _syncLock;
	private readonly ILogger<HandySyncOrchestrator> _logger;

	/// <summary>
	/// Inicializa dependencias de persistencia, HTTP Handy y candado.
	/// </summary>
	public HandySyncOrchestrator(
		IHandySyncRepository repo,
		IDashboardInteligenciaRepository dashboardRepo,
		HandyApiClient handy,
		HandySyncLock syncLock,
		ILogger<HandySyncOrchestrator> logger)
	{
		_repo = repo;
		_dashboardRepo = dashboardRepo;
		_handy = handy;
		_syncLock = syncLock;
		_logger = logger;
	}

	/// <inheritdoc />
	public async Task<Response<HandySyncResultado>> SyncAsync(DtoSyncHandyNow request, CancellationToken ct = default)
	{
		if (!_syncLock.TryEnter())
		{
			return Response<HandySyncResultado>.BadResult(
				"Ya hay una sincronización en curso. Espere a que termine.",
				new HandySyncResultado { vchMessage = "Sync en curso" });
		}

		try
		{
			var empresa = request.iIdEmpresa <= 0 ? 1 : request.iIdEmpresa;
			var token = await GetCfgAsync(empresa, "HANDY_BEARER_TOKEN");
			if (string.IsNullOrWhiteSpace(token))
			{
				return Response<HandySyncResultado>.BadResult(
					"Configure el API Key de Handy antes de sincronizar.",
					new HandySyncResultado { vchMessage = "Sin API Key" });
			}

			var baseUrl = await GetCfgAsync(empresa, "HANDY_BASE_URL");
			if (string.IsNullOrWhiteSpace(baseUrl))
			{
				baseUrl = "https://hub.handy.la/api/v2";
			}

			var backfillDays = 90;
			var rawDays = await GetCfgAsync(empresa, "HANDY_BACKFILL_DAYS");
			if (int.TryParse(rawDays, out var parsed) && parsed > 0)
			{
				backfillDays = parsed;
			}

			var detalle = new StringBuilder();
			var counters = new SyncCounters();

			// 1) Catálogos maestros (ventana amplia = backfill de altas/actualizaciones)
			var masterStart = DateTime.UtcNow.AddYears(-10);
			var masterEnd = DateTime.UtcNow.AddMinutes(5);
			await RunResourceAsync(empresa, "user", async () =>
			{
				var list = await _handy.FetchAllAsync(baseUrl, token, "user", "users",
					MasterQuery(masterStart, masterEnd), ct);
				var upserts = 0;
				foreach (var u in list)
				{
					var id = GetLong(u, "id");
					if (id <= 0) continue;
					var r = await _repo.spSaveUsuario(new spSaveUsuario.Request
					{
						iIdEmpresa = empresa,
						biIdHandy = id,
						vchNombre = GetString(u, "name"),
						vchRol = GetNestedString(u, "role", "description"),
						vchTelefono = GetString(u, "phone"),
						bEnabled = GetBool(u, "enabled", true),
						bDeleted = GetBool(u, "deleted", false)
					});
					if (r.bResult) upserts++;
				}

				return (list.Count, upserts, 0, $"{list.Count} leídos / {upserts} upsert");
			}, detalle, counters, ct);

			await RunResourceAsync(empresa, "product", async () =>
			{
				var list = await _handy.FetchAllAsync(baseUrl, token, "product", "products",
					MasterQuery(masterStart, masterEnd), ct);
				var upserts = 0;
				foreach (var p in list)
				{
					var id = GetLong(p, "id");
					if (id <= 0) continue;
					var r = await _repo.spSaveProducto(new spSaveProducto.Request
					{
						iIdEmpresa = empresa,
						biIdHandy = id,
						vchCodigo = GetString(p, "code"),
						vchDescripcion = GetString(p, "description"),
						biIdHandyCat = GetNestedLong(p, "category", "id"),
						biIdHandyFam = GetNestedLong(p, "family", "id"),
						bEnabled = GetBool(p, "enabled", true),
						bDeleted = GetBool(p, "deleted", false)
					});
					if (r.bResult) upserts++;
				}

				return (list.Count, upserts, 0, $"{list.Count} leídos / {upserts} upsert");
			}, detalle, counters, ct);

			await RunResourceAsync(empresa, "customer", async () =>
			{
				var list = await _handy.FetchAllAsync(baseUrl, token, "customer", "customers",
					MasterQuery(masterStart, masterEnd), ct);
				var upserts = 0;
				foreach (var c in list)
				{
					var id = GetLong(c, "id");
					if (id <= 0) continue;

					// Zona / categoría embebidas: upsert rápido antes del cliente
					var zonaId = GetNestedLong(c, "zone", "id");
					if (zonaId > 0)
					{
						await _repo.spSaveZona(new spSaveZona.Request
						{
							iIdEmpresa = empresa,
							biIdHandy = zonaId,
							vchDescripcion = GetNestedString(c, "zone", "description"),
							bEnabled = true
						});
					}

					var catId = GetNestedLong(c, "category", "id");
					if (catId > 0)
					{
						await _repo.spSaveCategoriaCliente(new spSaveCategoriaCliente.Request
						{
							iIdEmpresa = empresa,
							biIdHandy = catId,
							vchDescripcion = GetNestedString(c, "category", "description"),
							bEnabled = true
						});
					}

					var r = await _repo.spSaveCliente(new spSaveCliente.Request
					{
						iIdEmpresa = empresa,
						biIdHandy = id,
						vchCodigo = GetString(c, "code"),
						vchDescripcion = GetString(c, "description"),
						vchOwner = GetString(c, "owner"),
						vchDireccion = FirstNonEmpty(GetString(c, "address"), GetString(c, "street")),
						vchColonia = GetString(c, "neighborhood"),
						vchCiudad = GetString(c, "city"),
						vchCodigoPostal = GetString(c, "zipCode"),
						dcLatitud = GetDecimal(c, "latitude"),
						dcLongitud = GetDecimal(c, "longitude"),
						biIdHandyZona = zonaId,
						biIdHandyCategoria = catId,
						mLimiteCredito = GetDecimal(c, "creditLimit"),
						iDiasCredito = GetInt(c, "creditDays"),
						bProspecto = GetBool(c, "isProspect", false) || GetBool(c, "prospect", false),
						bEnabled = GetBool(c, "enabled", true),
						bDeleted = GetBool(c, "deleted", false),
						dtAltaUtc = GetDate(c, "dateCreated") ?? GetDate(c, "mobileDateCreated")
					});
					if (r.bResult) upserts++;
				}

				return (list.Count, upserts, 0, $"{list.Count} leídos / {upserts} upsert");
			}, detalle, counters, ct);

			// 2) Ventana operativa (pedidos / cobranza / visitas / rutas)
			var (winStart, winEnd) = await ResolveWindowAsync(empresa, "salesOrder", backfillDays, request.bFullBackfill);
			await SyncSalesOrdersAsync(empresa, baseUrl, token, winStart, winEnd, detalle, counters, ct);
			await AdvanceCursorAsync(empresa, "salesOrder", winEnd);

			var (payStart, payEnd) = await ResolveWindowAsync(empresa, "paymentLog", backfillDays, request.bFullBackfill);
			await RunResourceAsync(empresa, "paymentLog", async () =>
			{
				var list = await _handy.FetchAllAsync(baseUrl, token, "paymentLog", "paymentLogs",
					DateQuery(payStart, payEnd, "dateCreated"), ct);
				var upserts = 0;
				foreach (var pay in list)
				{
					var id = GetLong(pay, "id");
					if (id <= 0) continue;
					var r = await _repo.spSaveCobranza(new spSaveCobranza.Request
					{
						iIdEmpresa = empresa,
						biIdHandy = id,
						biIdHandyCliente = GetNestedLong(pay, "customer", "id"),
						vchClienteCodigo = GetNestedString(pay, "customer", "code"),
						biIdHandyUsuario = GetNestedLong(pay, "createdBy", "id"),
						vchTipoPago = NormalizePaymentType(GetString(pay, "paymentType"), GetNestedString(pay, "paymentType", "description")),
						mMonto = GetDecimal(pay, "amount"),
						vchReferencia = GetString(pay, "reference"),
						vchComentario = GetString(pay, "comment"),
						dtRegistroUtc = GetDate(pay, "dateLogged") ?? GetDate(pay, "dateCreated") ?? GetDate(pay, "mobileDateCreated"),
						bEnabled = GetBool(pay, "enabled", true),
						biIdHandyEditadoDe = GetNestedLong(pay, "editedFrom", "id"),
						bDeleted = GetBool(pay, "deleted", false)
					});
					if (r.bResult) upserts++;
				}

				return (list.Count, upserts, 0, $"{list.Count} leídos / {upserts} upsert");
			}, detalle, counters, ct);
			await AdvanceCursorAsync(empresa, "paymentLog", payEnd);

			var (visStart, visEnd) = await ResolveWindowAsync(empresa, "visit", backfillDays, request.bFullBackfill);
			await RunResourceAsync(empresa, "visit", async () =>
			{
				var list = await _handy.FetchAllAsync(baseUrl, token, "visit", "visits",
					DateQuery(visStart, visEnd, "start"), ct);
				var upserts = 0;
				foreach (var v in list)
				{
					var id = GetLong(v, "id");
					if (id <= 0) continue;

					var resId = GetNestedLong(v, "result", "id");
					if (resId > 0)
					{
						await _repo.spSaveResultadoVisita(new spSaveResultadoVisita.Request
						{
							iIdEmpresa = empresa,
							biIdHandy = resId,
							vchCodigo = GetNestedString(v, "result", "code"),
							vchDescripcion = GetNestedString(v, "result", "description"),
							bEfectivo = GetNestedBool(v, "result", "effective", false),
							bEnabled = true
						});
					}

					var start = GetDate(v, "start") ?? GetDate(v, "dateCreated");
					var end = GetDate(v, "end");
					var mins = 0;
					if (start.HasValue && end.HasValue && end > start)
					{
						mins = (int)(end.Value - start.Value).TotalMinutes;
					}

					var r = await _repo.spSaveVisita(new spSaveVisita.Request
					{
						iIdEmpresa = empresa,
						biIdHandy = id,
						biIdHandyCliente = GetNestedLong(v, "customer", "id"),
						vchClienteCodigo = GetNestedString(v, "customer", "code"),
						biIdHandyUsuario = GetNestedLong(v, "createdBy", "id"),
						biIdHandyResultado = resId,
						vchCodigoResultado = GetNestedString(v, "result", "code"),
						dtInicioUtc = start,
						dtFinUtc = end,
						dcLatitud = GetDecimal(v, "latitude"),
						dcLongitud = GetDecimal(v, "longitude"),
						iMinutosDuracion = mins,
						bDeleted = GetBool(v, "deleted", false)
					});
					if (r.bResult) upserts++;
				}

				return (list.Count, upserts, 0, $"{list.Count} leídos / {upserts} upsert");
			}, detalle, counters, ct);
			await AdvanceCursorAsync(empresa, "visit", visEnd);

			var (routeStart, routeEnd) = await ResolveWindowAsync(empresa, "route", backfillDays, request.bFullBackfill);
			await RunResourceAsync(empresa, "route", async () =>
			{
				var list = await _handy.FetchAllAsync(baseUrl, token, "route", "routes",
					DateQuery(routeStart, routeEnd, "dateCreated"), ct);
				var upserts = 0;
				foreach (var rt in list)
				{
					var id = GetLong(rt, "id");
					if (id <= 0) continue;
					var apertura = GetDate(rt, "mobileDateCreated") ?? GetDate(rt, "dateCreated");
					var r = await _repo.spSaveRuta(new spSaveRuta.Request
					{
						iIdEmpresa = empresa,
						biIdHandy = id,
						biIdHandyUsuario = GetNestedLong(rt, "user", "id") != 0
							? GetNestedLong(rt, "user", "id")
							: GetNestedLong(rt, "createdBy", "id"),
						dtFechaNegocio = apertura?.Date,
						dtAperturaUtc = apertura,
						dtTerminadaUsuarioUtc = GetDate(rt, "dateFinishedByUser"),
						dtCierreUtc = GetDate(rt, "dateClosed"),
						bCerrada = GetBool(rt, "closed", false),
						bCancelada = GetBool(rt, "cancelled", false) || GetBool(rt, "canceled", false),
						bDeleted = GetBool(rt, "deleted", false)
					});
					if (r.bResult) upserts++;
				}

				return (list.Count, upserts, 0, $"{list.Count} leídos / {upserts} upsert");
			}, detalle, counters, ct);
			await AdvanceCursorAsync(empresa, "route", routeEnd);

			var resultado = new HandySyncResultado
			{
				iRecursosOk = counters.Ok,
				iRecursosError = counters.Err,
				dtFinUtc = DateTime.UtcNow,
				vchMessage = counters.Err == 0 ? "Sincronización Handy completada." : "Sincronización terminó con errores parciales.",
				vchDetalle = detalle.ToString()
			};

			if (counters.Ok == 0 && counters.Err > 0)
			{
				return Response<HandySyncResultado>.BadResult(resultado.vchMessage, resultado);
			}

			return new Response<HandySyncResultado>
			{
				IsSuccess = true,
				Message = resultado.vchMessage,
				Data = resultado
			};
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "Handy sync failed");
			return Response<HandySyncResultado>.BadResult(ex.Message, new HandySyncResultado
			{
				vchMessage = ex.Message,
				dtFinUtc = DateTime.UtcNow
			});
		}
		finally
		{
			_syncLock.Exit();
		}
	}

	private async Task SyncSalesOrdersAsync(
		int empresa,
		string baseUrl,
		string token,
		DateTime winStart,
		DateTime winEnd,
		StringBuilder detalle,
		SyncCounters counters,
		CancellationToken ct)
	{
		await RunResourceAsync(empresa, "salesOrder", async () =>
		{
			var list = await _handy.FetchAllAsync(baseUrl, token, "salesOrder", "salesOrders",
				DateQuery(winStart, winEnd, "dateCreated"), ct);
			var upserts = 0;
			var errors = 0;
			foreach (var so in list)
			{
				var id = GetLong(so, "id");
				if (id <= 0) continue;

				var items = new List<DTPedidoDetalle>();
				if (so.TryGetProperty("items", out var itemsEl) && itemsEl.ValueKind == JsonValueKind.Array)
				{
					foreach (var it in itemsEl.EnumerateArray())
					{
						var isReturn = GetBool(it, "isReturn", false);
						var motivoId = GetNestedLong(it, "returnReason", "id");
						if (motivoId > 0)
						{
							var tipo = InferReturnType(GetNestedString(it, "returnReason", "description"));
							await _repo.spSaveMotivoDevolucion(new spSaveMotivoDevolucion.Request
							{
								iIdEmpresa = empresa,
								biIdHandy = motivoId,
								vchDescripcion = GetNestedString(it, "returnReason", "description"),
								vchTipo = tipo,
								bEnabled = true
							});
						}

						items.Add(new DTPedidoDetalle
						{
							biIdHandyItem = GetLong(it, "id"),
							iIdProducto = 0,
							vchProductoCodigo = GetNestedString(it, "product", "code"),
							dcCantidad = GetDecimal(it, "quantity"),
							dcCantidadEntregada = GetDecimal(it, "delivered"),
							mPrecio = GetDecimal(it, "price"),
							mDescuento = GetDecimal(it, "discount"),
							mTotal = GetDecimal(it, "total"),
							bDevolucion = isReturn,
							iIdMotivoDevolucion = 0 // SP resuelve por biIdHandy del motivo vía iId si ya mapeamos; dejamos 0 y descripción local
						});

						// Asegurar producto embebido
						var prodId = GetNestedLong(it, "product", "id");
						if (prodId > 0)
						{
							await _repo.spSaveProducto(new spSaveProducto.Request
							{
								iIdEmpresa = empresa,
								biIdHandy = prodId,
								vchCodigo = GetNestedString(it, "product", "code"),
								vchDescripcion = GetNestedString(it, "product", "description"),
								biIdHandyCat = GetNestedLong(GetNested(it, "product"), "category", "id"),
								biIdHandyFam = GetNestedLong(GetNested(it, "product"), "family", "id"),
								bEnabled = true
							});
						}
					}
				}

				var salesType = FirstNonEmpty(
					GetString(so, "salesType"),
					GetNestedString(so, "salesType", "name"),
					InferSalesType(so, items));

				var r = await _repo.spSavePedido(new spSavePedido.Request
				{
					iIdEmpresa = empresa,
					biIdHandy = id,
					vchExternalId = GetString(so, "externalId"),
					biIdHandyCliente = GetNestedLong(so, "customer", "id"),
					vchClienteCodigo = GetNestedString(so, "customer", "code"),
					biIdHandyUsuario = GetNestedLong(so, "createdBy", "id"),
					biIdHandyRuta = GetNestedLong(so, "route", "id"),
					vchTipoVenta = salesType,
					vchEstatusOperativo = FirstNonEmpty(GetString(so, "prettyOperativeStatus"), GetString(so, "operativeStatus")),
					vchTipoPagoRuta = GetString(so, "routeSalePaymentType"),
					mTotal = GetDecimal(so, "totalSales") != 0 ? GetDecimal(so, "totalSales") : items.Sum(x => x.mTotal),
					dcLatitud = GetDecimal(so, "latitude"),
					dcLongitud = GetDecimal(so, "longitude"),
					bCapturadoEnSitio = GetBool(so, "tookInPlace", false),
					dtCapturaUtc = GetDate(so, "mobileDateCreated") ?? GetDate(so, "dateCreated"),
					dtServidorUtc = GetDate(so, "dateCreated"),
					dtEntregaProgramada = GetDate(so, "scheduledDateForDelivery")?.Date,
					bDeleted = GetBool(so, "deleted", false),
					Detalle = items
				});

				if (r.bResult) upserts++;
				else errors++;
			}

			return (list.Count, upserts, errors, $"{list.Count} leídos / {upserts} upsert / {errors} err");
		}, detalle, counters, ct);
	}

	private async Task RunResourceAsync(
		int empresa,
		string recurso,
		Func<Task<(int leidos, int upserts, int errores, string msg)>> work,
		StringBuilder detalle,
		SyncCounters counters,
		CancellationToken ct)
	{
		ct.ThrowIfCancellationRequested();
		var start = await _repo.spSaveSyncEjecucionStart(new spSaveSyncEjecucionStart.Request
		{
			iIdEmpresa = empresa,
			vchRecurso = recurso
		});

		try
		{
			var (leidos, upserts, errores, msg) = await work();
			await _repo.spSaveSyncEjecucionEnd(new spSaveSyncEjecucionEnd.Request
			{
				iIdSyncEjecucion = start.iIdSyncEjecucion,
				iRegistrosLeidos = leidos,
				iRegistrosUpsert = upserts,
				iRegistrosError = errores,
				vchMensaje = msg,
				bOk = errores == 0
			});
			detalle.AppendLine($"{recurso}: {msg}");
			if (errores == 0) counters.Ok++;
			else counters.Err++;
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "Error sync resource {Recurso}", recurso);
			await _repo.spSaveSyncEjecucionEnd(new spSaveSyncEjecucionEnd.Request
			{
				iIdSyncEjecucion = start.iIdSyncEjecucion,
				iRegistrosLeidos = 0,
				iRegistrosUpsert = 0,
				iRegistrosError = 1,
				vchMensaje = ex.Message,
				bOk = false
			});
			detalle.AppendLine($"{recurso}: ERROR {ex.Message}");
			counters.Err++;
		}
	}

	/// <summary>Contadores mutables para evitar <c>ref</c> en métodos async.</summary>
	private sealed class SyncCounters
	{
		public int Ok { get; set; }
		public int Err { get; set; }
	}

	private async Task<(DateTime start, DateTime end)> ResolveWindowAsync(
		int empresa, string recurso, int backfillDays, bool forceFull)
	{
		var end = DateTime.UtcNow.AddMinutes(2);
		if (forceFull)
		{
			return (end.AddDays(-backfillDays), end);
		}

		// Cursor: reutiliza SyncCursor vía spSaveHandySyncCursor solo al avanzar;
		// para leer, consultamos estado Cfg + heurística: si no hay cursor, backfill.
		var cursorKey = $"HANDY_CURSOR_{recurso.ToUpperInvariant()}";
		var raw = await GetCfgAsync(empresa, cursorKey);
		if (DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var cursor)
			&& cursor > DateTime.Parse("2000-01-01"))
		{
			// Solape de 15 min para no perder bordes
			return (cursor.AddMinutes(-15), end);
		}

		return (end.AddDays(-backfillDays), end);
	}

	private async Task AdvanceCursorAsync(int empresa, string recurso, DateTime endUtc)
	{
		var cursorKey = $"HANDY_CURSOR_{recurso.ToUpperInvariant()}";
		await _repo.spSaveCfgParametro(new spSaveCfgParametro.Request
		{
			iIdEmpresa = empresa,
			vchClave = cursorKey,
			vchValor = endUtc.ToString("o", CultureInfo.InvariantCulture),
			vchDescripcion = $"Cursor UTC último sync Handy {recurso}"
		});

		await _dashboardRepo.spSaveHandySyncCursor(new spSaveHandySyncCursor.Request
		{
			iIdEmpresa = empresa,
			vchRecurso = recurso,
			vchFiltroFecha = "dateCreated",
			dtCursorUtc = endUtc,
			iPagina = 1,
			bBackfillCompleto = true,
			vchHashEstado = endUtc.Ticks.ToString(CultureInfo.InvariantCulture)
		});
	}

	private async Task<string> GetCfgAsync(int empresa, string clave)
	{
		var r = await _repo.spGetCfgParametro(new spGetCfgParametro.Request
		{
			iIdEmpresa = empresa,
			vchClave = clave
		});
		return r.bResult ? (r.vchValor ?? string.Empty) : string.Empty;
	}

	private static Dictionary<string, string?> MasterQuery(DateTime start, DateTime end) => new()
	{
		["start"] = HandyApiClient.FormatHandyDate(start),
		["end"] = HandyApiClient.FormatHandyDate(end),
		["page"] = "1",
		["max"] = "100",
		["order"] = "asc",
		["sort"] = "dateCreated",
		["filterWithDate"] = "lastUpdated",
		["enabled"] = "true"
	};

	private static Dictionary<string, string?> DateQuery(DateTime start, DateTime end, string filterWithDate) => new()
	{
		["start"] = HandyApiClient.FormatHandyDate(start),
		["end"] = HandyApiClient.FormatHandyDate(end),
		["page"] = "1",
		["max"] = "100",
		["order"] = "asc",
		["sort"] = filterWithDate,
		["filterWithDate"] = filterWithDate
	};

	private static string InferSalesType(JsonElement so, List<DTPedidoDetalle> items)
	{
		if (items.Any(i => i.bDevolucion) && items.All(i => i.bDevolucion || i.mTotal <= 0))
		{
			return "RETURNSALE";
		}

		var routePay = GetString(so, "routeSalePaymentType");
		if (!string.IsNullOrWhiteSpace(routePay))
		{
			return "ROUTESALE";
		}

		return "PRESALE";
	}

	private static string InferReturnType(string description)
	{
		var d = (description ?? string.Empty).ToLowerInvariant();
		if (d.Contains("merma") || d.Contains("ullage") || d.Contains("caduc") || d.Contains("descomp"))
		{
			return "ullage";
		}

		return "return";
	}

	private static string NormalizePaymentType(string raw, string nested)
	{
		var v = FirstNonEmpty(raw, nested).ToLowerInvariant();
		if (v.Contains("transfer") || v.Contains("wire") || v.Contains("spei")) return "wire_transfer";
		if (v.Contains("check") || v.Contains("cheque")) return "check";
		if (v.Contains("debit")) return "debit_card";
		if (v.Contains("credit") && v.Contains("card")) return "credit_card";
		if (v.Contains("cash") || v.Contains("efectivo")) return "cash";
		return string.IsNullOrWhiteSpace(v) ? "cash" : v;
	}

	private static JsonElement GetNested(JsonElement parent, string name)
	{
		if (parent.ValueKind == JsonValueKind.Object && parent.TryGetProperty(name, out var el))
		{
			return el;
		}

		return default;
	}

	private static long GetLong(JsonElement el, string name)
	{
		if (el.ValueKind != JsonValueKind.Object || !el.TryGetProperty(name, out var p)) return 0;
		if (p.ValueKind == JsonValueKind.Number && p.TryGetInt64(out var n)) return n;
		if (p.ValueKind == JsonValueKind.String && long.TryParse(p.GetString(), out var s)) return s;
		return 0;
	}

	private static int GetInt(JsonElement el, string name)
	{
		if (el.ValueKind != JsonValueKind.Object || !el.TryGetProperty(name, out var p)) return 0;
		if (p.ValueKind == JsonValueKind.Number && p.TryGetInt32(out var n)) return n;
		if (p.ValueKind == JsonValueKind.String && int.TryParse(p.GetString(), out var s)) return s;
		return 0;
	}

	private static decimal GetDecimal(JsonElement el, string name)
	{
		if (el.ValueKind != JsonValueKind.Object || !el.TryGetProperty(name, out var p)) return 0;
		if (p.ValueKind == JsonValueKind.Number && p.TryGetDecimal(out var n)) return n;
		if (p.ValueKind == JsonValueKind.String
			&& decimal.TryParse(p.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var s))
		{
			return s;
		}

		return 0;
	}

	private static bool GetBool(JsonElement el, string name, bool defaultValue)
	{
		if (el.ValueKind != JsonValueKind.Object || !el.TryGetProperty(name, out var p)) return defaultValue;
		return p.ValueKind switch
		{
			JsonValueKind.True => true,
			JsonValueKind.False => false,
			JsonValueKind.String when bool.TryParse(p.GetString(), out var b) => b,
			_ => defaultValue
		};
	}

	private static string GetString(JsonElement el, string name)
	{
		if (el.ValueKind != JsonValueKind.Object || !el.TryGetProperty(name, out var p)) return string.Empty;
		return p.ValueKind switch
		{
			JsonValueKind.String => p.GetString() ?? string.Empty,
			JsonValueKind.Number => p.ToString(),
			JsonValueKind.True => "true",
			JsonValueKind.False => "false",
			_ => string.Empty
		};
	}

	private static long GetNestedLong(JsonElement el, string obj, string prop)
	{
		if (el.ValueKind != JsonValueKind.Object || !el.TryGetProperty(obj, out var nested)) return 0;
		if (nested.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) return 0;
		return GetLong(nested, prop);
	}

	private static string GetNestedString(JsonElement el, string obj, string prop)
	{
		if (el.ValueKind != JsonValueKind.Object || !el.TryGetProperty(obj, out var nested)) return string.Empty;
		if (nested.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) return string.Empty;
		return GetString(nested, prop);
	}

	private static bool GetNestedBool(JsonElement el, string obj, string prop, bool defaultValue)
	{
		if (el.ValueKind != JsonValueKind.Object || !el.TryGetProperty(obj, out var nested)) return defaultValue;
		if (nested.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined) return defaultValue;
		return GetBool(nested, prop, defaultValue);
	}

	private static DateTime? GetDate(JsonElement el, string name)
	{
		if (el.ValueKind != JsonValueKind.Object || !el.TryGetProperty(name, out var p)) return null;
		if (p.ValueKind != JsonValueKind.String) return null;
		var s = p.GetString();
		if (string.IsNullOrWhiteSpace(s)) return null;
		if (DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var dt))
		{
			return dt.Kind == DateTimeKind.Unspecified ? DateTime.SpecifyKind(dt, DateTimeKind.Utc) : dt.ToUniversalTime();
		}

		return null;
	}

	private static string FirstNonEmpty(params string[] values) =>
		values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v)) ?? string.Empty;
}
