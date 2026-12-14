using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

using EngramaCoreStandar.Results;

using AguasMirador.API.EngramaLevels.Infrastructure.Entity;
using AguasMirador.API.EngramaLevels.Infrastructure.Interfaces;
using AguasMirador.Share.DtoModels.HandySync;
using AguasMirador.Share.Objects.HandySync;

namespace AguasMirador.API.Services.Handy;

/// <summary>
/// Orquesta polling Handy v2 → upserts TAMIA (maestros + pedidos/merma + cobranza + visitas + rutas).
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
			var token = HandyApiClient.NormalizeBearerToken(await GetCfgAsync(empresa, "HANDY_BEARER_TOKEN"));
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

			var backfillDays = 365;
			var rawDays = await GetCfgAsync(empresa, "HANDY_BACKFILL_DAYS");
			if (int.TryParse(rawDays, out var parsed) && parsed > 0)
			{
				backfillDays = Math.Min(parsed, 730);
			}

			var detalle = new StringBuilder();
			var counters = new SyncCounters();

			// 1) Catálogos (sin filtro de fecha: el inventario completo)
			var mastersOk = true;
			mastersOk &= await RunResourceAsync(empresa, "zone", async () =>
			{
				var list = await _handy.FetchAllAsync(baseUrl, token, "zone", "zones", CatalogQuery(), ct);
				var upserts = 0;
				foreach (var z in list)
				{
					var id = GetLong(z, "id");
					if (id <= 0) continue;
					var r = await _repo.spSaveZona(new spSaveZona.Request
					{
						iIdEmpresa = empresa,
						biIdHandy = id,
						vchDescripcion = FirstNonEmpty(GetString(z, "description"), GetString(z, "name")),
						bEnabled = GetBool(z, "enabled", true)
					});
					if (r.bResult) upserts++;
				}

				return (list.Count, upserts, 0, $"{list.Count} leídos / {upserts} upsert");
			}, detalle, counters, ct);

			mastersOk &= await RunResourceAsync(empresa, "category", async () =>
			{
				// /category en Handy = categorías de cliente (Restaurantes, Hotel…)
				var list = await _handy.FetchAllAsync(baseUrl, token, "category", "categories", CatalogQuery(), ct);
				var upserts = 0;
				foreach (var c in list)
				{
					var id = GetLong(c, "id");
					if (id <= 0) continue;
					var r = await _repo.spSaveCategoriaCliente(new spSaveCategoriaCliente.Request
					{
						iIdEmpresa = empresa,
						biIdHandy = id,
						vchDescripcion = GetString(c, "description"),
						bEnabled = GetBool(c, "enabled", true)
					});
					if (r.bResult) upserts++;
				}

				return (list.Count, upserts, 0, $"{list.Count} leídos / {upserts} upsert");
			}, detalle, counters, ct);

			mastersOk &= await RunResourceAsync(empresa, "productCategory", async () =>
			{
				var list = await _handy.FetchAllAsync(baseUrl, token, "productCategory", "productCategories", CatalogQuery(), ct);
				var upserts = 0;
				foreach (var c in list)
				{
					var id = GetLong(c, "id");
					if (id <= 0) continue;
					var r = await _repo.spSaveCategoriaProducto(new spSaveCategoriaProducto.Request
					{
						iIdEmpresa = empresa,
						biIdHandy = id,
						vchDescripcion = GetString(c, "description"),
						bEnabled = GetBool(c, "enabled", true)
					});
					if (r.bResult) upserts++;
				}

				return (list.Count, upserts, 0, $"{list.Count} leídos / {upserts} upsert");
			}, detalle, counters, ct);

			mastersOk &= await RunResourceAsync(empresa, "returnReason", async () =>
			{
				var list = await _handy.FetchAllAsync(baseUrl, token, "returnReason", "returnReasons", CatalogQuery(), ct);
				var upserts = 0;
				foreach (var m in list)
				{
					var id = GetLong(m, "id");
					if (id <= 0) continue;
					var desc = GetString(m, "description");
					var r = await _repo.spSaveMotivoDevolucion(new spSaveMotivoDevolucion.Request
					{
						iIdEmpresa = empresa,
						biIdHandy = id,
						vchDescripcion = desc,
						vchTipo = InferReturnType(desc),
						bEnabled = GetBool(m, "enabled", true)
					});
					if (r.bResult) upserts++;
				}

				return (list.Count, upserts, 0, $"{list.Count} leídos / {upserts} upsert");
			}, detalle, counters, ct);

			mastersOk &= await RunResourceAsync(empresa, "user", async () =>
			{
				var list = await _handy.FetchAllAsync(baseUrl, token, "user", "users", CatalogQuery(), ct);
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

			mastersOk &= await RunResourceAsync(empresa, "product", async () =>
			{
				var list = await _handy.FetchAllAsync(baseUrl, token, "product", "products", CatalogQuery(), ct);
				var upserts = 0;
				foreach (var p in list)
				{
					var id = GetLong(p, "id");
					if (id <= 0) continue;

					var famId = GetNestedLong(p, "family", "id");
					if (famId > 0)
					{
						await _repo.spSaveFamiliaProducto(new spSaveFamiliaProducto.Request
						{
							iIdEmpresa = empresa,
							biIdHandy = famId,
							vchDescripcion = GetNestedString(p, "family", "description"),
							bEnabled = true
						});
					}

					var catId = GetNestedLong(p, "category", "id");
					if (catId > 0)
					{
						await _repo.spSaveCategoriaProducto(new spSaveCategoriaProducto.Request
						{
							iIdEmpresa = empresa,
							biIdHandy = catId,
							vchDescripcion = GetNestedString(p, "category", "description"),
							bEnabled = true
						});
					}

					var codigo = GetString(p, "code");
					var desc = GetString(p, "description");
					var r = await _repo.spSaveProducto(new spSaveProducto.Request
					{
						iIdEmpresa = empresa,
						biIdHandy = id,
						vchCodigo = codigo,
						vchDescripcion = desc,
						biIdHandyCat = catId,
						biIdHandyFam = famId,
						bEnabled = GetBool(p, "enabled", true),
						bDeleted = GetBool(p, "deleted", false),
						mPrecio = FirstNonZero(GetDecimal(p, "price"), GetDecimal(p, "unitPrice")),
						dcCantidad = GetDecimal(p, "quantity"),
						vchBarcode = FirstNonEmpty(GetString(p, "barcode"), GetString(p, "barCode")),
						biIdHandyTax = GetNestedLong(p, "tax", "id"),
						vchTaxCode = FirstNonEmpty(GetNestedString(p, "tax", "code"), GetString(p, "taxCode")),
						vchSatProductCode = FirstNonEmpty(GetNestedString(p, "satProduct", "code"), GetString(p, "satProductCode")),
						vchSatUnitCode = FirstNonEmpty(GetNestedString(p, "satUnit", "code"), GetString(p, "satUnitCode")),
						dcUnitsPerPackage = FirstNonZero(GetDecimal(p, "unitsPerPackage"), GetDecimal(p, "unitPerPackage")),
						nvchJsonRaw = TruncateRaw(p)
					});
					if (r.bResult)
					{
						upserts++;
						await TrySaveProductoAtributoAsync(empresa, r.iIdProducto, codigo, desc);
					}
				}

				return (list.Count, upserts, 0, $"{list.Count} leídos / {upserts} upsert");
			}, detalle, counters, ct);

			mastersOk &= await RunResourceAsync(empresa, "customer", async () =>
			{
				var list = await _handy.FetchAllAsync(baseUrl, token, "customer", "customers", CatalogQuery(), ct);
				var upserts = 0;
				foreach (var c in list)
				{
					var id = GetLong(c, "id");
					if (id <= 0) continue;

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
						mLimiteCredito = GetDecimal(c, "creditLimit") != 0 ? GetDecimal(c, "creditLimit") : GetDecimal(c, "credit"),
						iDiasCredito = GetInt(c, "creditDays"),
						bProspecto = GetBool(c, "isProspect", false) || GetBool(c, "prospect", false),
						bEnabled = GetBool(c, "enabled", true),
						bDeleted = GetBool(c, "deleted", false),
						dtAltaUtc = GetDate(c, "dateCreated") ?? GetDate(c, "mobileDateCreated"),
						vchTelefono = FirstNonEmpty(GetString(c, "phoneNumber"), GetString(c, "phone"), GetString(c, "mobile"), GetString(c, "cellphone")),
						vchEmail = GetString(c, "email"),
						mSaldo = FirstNonZero(GetDecimal(c, "balance"), GetDecimal(c, "currentBalance")),
						vchPriceListCode = FirstNonEmpty(GetNestedString(c, "priceList", "code"), GetString(c, "priceListCode")),
						biIdHandyPriceList = GetNestedLong(c, "priceList", "id"),
						vchRfc = FirstNonEmpty(GetString(c, "rfc"), GetString(c, "taxId"), GetString(c, "businessName")),
						nvchJsonRaw = TruncateRaw(c)
					});
					if (r.bResult) upserts++;
				}

				return (list.Count, upserts, 0, $"{list.Count} leídos / {upserts} upsert");
			}, detalle, counters, ct);

			if (!mastersOk)
			{
				// No abortar todo el sync: un corte TLS en customer page N no debe impedir pedidos/visitas.
				detalle.AppendLine("Advertencia: falló al menos un catálogo maestro; se continúa con operativos.");
				_logger.LogWarning("Handy sync: catálogo maestro con error; se continúa. Detalle: {Detalle}", detalle.ToString());
			}

			// 2) Operativos (ventanas; full backfill en trozos de 7 días para no perder cursor)
			var salesOk = await SyncSalesOrdersWindowedAsync(
				empresa, baseUrl, token, backfillDays, request.bFullBackfill, detalle, counters, ct);

			var (payStart, payEnd) = await ResolveWindowAsync(empresa, "paymentLog", backfillDays, request.bFullBackfill);
			var payOk = await RunResourceAsync(empresa, "paymentLog", async () =>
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
			if (payOk) await AdvanceCursorAsync(empresa, "paymentLog", payEnd);

			var (visStart, visEnd) = await ResolveWindowAsync(empresa, "visit", backfillDays, request.bFullBackfill);
			var visOk = await RunResourceAsync(empresa, "visit", async () =>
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
			if (visOk) await AdvanceCursorAsync(empresa, "visit", visEnd);

			var (routeStart, routeEnd) = await ResolveWindowAsync(empresa, "route", backfillDays, request.bFullBackfill);
			var routeOk = await RunResourceAsync(empresa, "route", async () =>
			{
				var list = await _handy.FetchAllAsync(baseUrl, token, "route", "routes",
					DateQuery(routeStart, routeEnd, "dateCreated"), ct);
				var upserts = 0;
				foreach (var rt in list)
				{
					var id = GetLong(rt, "id");
					if (id <= 0) continue;

					var userId = GetNestedLong(rt, "user", "id");
					if (userId <= 0) userId = GetNestedLong(rt, "createdBy", "id");
					if (userId > 0)
					{
						// Asegura repartidor/vendedor antes de la ruta
						await _repo.spSaveUsuario(new spSaveUsuario.Request
						{
							iIdEmpresa = empresa,
							biIdHandy = userId,
							vchNombre = FirstNonEmpty(
								GetNestedString(rt, "user", "name"),
								GetNestedString(rt, "createdBy", "name")),
							vchRol = "Usuario móvil",
							bEnabled = true
						});
					}

					var apertura = GetDate(rt, "mobileDateCreated") ?? GetDate(rt, "dateCreated");
					var r = await _repo.spSaveRuta(new spSaveRuta.Request
					{
						iIdEmpresa = empresa,
						biIdHandy = id,
						biIdHandyUsuario = userId,
						dtFechaNegocio = apertura?.Date,
						dtAperturaUtc = apertura,
						dtTerminadaUsuarioUtc = GetDate(rt, "dateFinishedByUser"),
						dtCierreUtc = GetDate(rt, "dateClosed"),
						bCerrada = GetBool(rt, "closed", false) || GetDate(rt, "dateClosed").HasValue,
						bCancelada = GetBool(rt, "canceled", false) || GetBool(rt, "cancelled", false),
						bDeleted = GetBool(rt, "deleted", false)
					});
					if (r.bResult) upserts++;
				}

				return (list.Count, upserts, 0, $"{list.Count} leídos / {upserts} upsert");
			}, detalle, counters, ct);
			if (routeOk) await AdvanceCursorAsync(empresa, "route", routeEnd);

			// 3) Recursos ampliados (espejo según catálogo Handy; errores no abortan maestros)
			await SyncExtendedResourcesAsync(empresa, baseUrl, token, backfillDays, request.bFullBackfill, detalle, counters, ct);

			var resultado = new HandySyncResultado
			{
				iRecursosOk = counters.Ok,
				iRecursosError = counters.Err,
				dtFinUtc = DateTime.UtcNow,
				vchMessage = counters.Err == 0 ? "Sincronización Handy completada." : "Sincronización terminó con errores parciales.",
				vchDetalle = detalle.ToString()
			};

			if (!salesOk || counters.Err > 0 && counters.Ok == 0)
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

	/// <summary>
	/// Sync de priceList, salesGoal, inventory, tax/SAT, creditNote, promotion, scheduledVisit, etc.
	/// </summary>
	private async Task SyncExtendedResourcesAsync(
		int empresa,
		string baseUrl,
		string token,
		int backfillDays,
		bool fullBackfill,
		StringBuilder detalle,
		SyncCounters counters,
		CancellationToken ct)
	{
		await RunResourceAsync(empresa, "priceList", async () =>
		{
			var list = await _handy.FetchAllAsync(baseUrl, token, "priceList", "priceLists", CatalogQuery(), ct);
			var upserts = 0;
			foreach (var pl in list)
			{
				var id = GetLong(pl, "id");
				if (id <= 0) continue;
				var r = await _repo.spSaveListaPrecio(new spSaveListaPrecio.Request
				{
					iIdEmpresa = empresa,
					biIdHandy = id,
					vchCodigo = GetString(pl, "code"),
					vchDescripcion = GetString(pl, "description"),
					bEnabled = GetBool(pl, "enabled", true),
					bDeleted = GetBool(pl, "deleted", false),
					nvchJsonRaw = TruncateRaw(pl)
				});
				if (r.bResult) upserts++;
			}
			return (list.Count, upserts, 0, $"{list.Count} leídos / {upserts} upsert");
		}, detalle, counters, ct);

		// customerProductPrice / quantityDiscount: probe vacío o payload no usable en este tenant → limpia fase 3

		await RunResourceAsync(empresa, "salesGoal", async () =>
		{
			var list = await _handy.FetchAllAsync(baseUrl, token, "salesGoal", "salesGoals", CatalogQuery(), ct);
			var upserts = 0;
			foreach (var g in list)
			{
				var id = GetLong(g, "id");
				if (id <= 0) continue;
				var r = await _repo.spSaveMetaVenta(new spSaveMetaVenta.Request
				{
					iIdEmpresa = empresa,
					biIdHandy = id,
					biIdHandyUsuario = FirstNonZeroLong(GetNestedLong(g, "user", "id"), GetNestedLong(g, "createdBy", "id")),
					mMeta = FirstNonZero(GetDecimal(g, "goalAmount"), GetDecimal(g, "amount"), GetDecimal(g, "goal"), GetDecimal(g, "value")),
					vchPeriodicidad = FirstNonEmpty(GetString(g, "periodicity"), GetString(g, "period"), GetString(g, "frequency"), GetString(g, "type")),
					dtInicio = GetDate(g, "startDate") ?? GetDate(g, "dateCreated") ?? GetDate(g, "from"),
					bDeleted = GetBool(g, "deleted", false)
				});
				if (r.bResult) upserts++;
			}
			return (list.Count, upserts, 0, $"{list.Count} leídos / {upserts} upsert");
		}, detalle, counters, ct);

		await RunResourceAsync(empresa, "inventory", async () =>
		{
			await _repo.spClearInventarioHandy(new spClearInventarioHandy.Request { iIdEmpresa = empresa });
			var list = await _handy.FetchAllAsync(baseUrl, token, "inventory", "inventories", CatalogQuery(), ct);
			var upserts = 0;
			foreach (var inv in list)
			{
				var r = await _repo.spSaveInventarioHandy(new spSaveInventarioHandy.Request
				{
					iIdEmpresa = empresa,
					biIdHandy = GetLong(inv, "id"),
					biIdHandyUsuario = FirstNonZeroLong(GetNestedLong(inv, "user", "id"), GetNestedLong(inv, "createdBy", "id")),
					// Handy /inventory suele traer code del producto a nivel raíz
					vchProductoCodigo = FirstNonEmpty(GetString(inv, "code"), GetNestedString(inv, "product", "code"), GetString(inv, "productCode")),
					dcCantidad = FirstNonZero(GetDecimal(inv, "quantity"), GetDecimal(inv, "existenciesOnRoute"), GetDecimal(inv, "amount")),
					nvchJsonRaw = TruncateRaw(inv)
				});
				if (r.bResult) upserts++;
			}
			return (list.Count, upserts, 0, $"{list.Count} leídos / {upserts} upsert");
		}, detalle, counters, ct);

		// inventory/movement: 404 en tenant → limpia fase 3

		await RunResourceAsync(empresa, "tax", async () =>
		{
			var list = await _handy.FetchAllAsync(baseUrl, token, "tax", "taxes", CatalogQuery(), ct);
			var upserts = 0;
			foreach (var t in list)
			{
				var id = GetLong(t, "id");
				if (id <= 0) continue;
				var r = await _repo.spSaveImpuestoHandy(new spSaveImpuestoHandy.Request
				{
					iIdEmpresa = empresa,
					biIdHandy = id,
					vchCodigo = GetString(t, "code"),
					vchDescripcion = GetString(t, "description"),
					dcTasa = FirstNonZero(GetDecimal(t, "amount"), GetDecimal(t, "rate"), GetDecimal(t, "percentage"), GetDecimal(t, "value")),
					bEnabled = GetBool(t, "enabled", true),
					nvchJsonRaw = TruncateRaw(t)
				});
				if (r.bResult) upserts++;
			}
			return (list.Count, upserts, 0, $"{list.Count} leídos / {upserts} upsert");
		}, detalle, counters, ct);

		// SAT es catálogo nacional enorme: solo 1 página como muestra (códigos viven en Producto).
		await RunResourceAsync(empresa, "satProduct", async () =>
		{
			var list = await _handy.FetchAllAsync(baseUrl, token, "satProduct", "satProducts", CatalogQuery(), ct, maxPages: 1);
			var upserts = 0;
			foreach (var s in list)
			{
				var code = GetString(s, "code");
				if (string.IsNullOrWhiteSpace(code)) continue;
				var r = await _repo.spSaveSatCatalogoHandy(new spSaveSatCatalogoHandy.Request
				{
					iIdEmpresa = empresa,
					vchTipo = "PRODUCT",
					vchCodigo = code,
					vchDescripcion = GetString(s, "description"),
					nvchJsonRaw = TruncateRaw(s)
				});
				if (r.bResult) upserts++;
			}
			return (list.Count, upserts, 0, $"{list.Count} leídos / {upserts} upsert (1 pág)");
		}, detalle, counters, ct);

		await RunResourceAsync(empresa, "satUnit", async () =>
		{
			var list = await _handy.FetchAllAsync(baseUrl, token, "satUnit", "satUnits", CatalogQuery(), ct, maxPages: 1);
			var upserts = 0;
			foreach (var s in list)
			{
				var code = GetString(s, "code");
				if (string.IsNullOrWhiteSpace(code)) continue;
				var r = await _repo.spSaveSatCatalogoHandy(new spSaveSatCatalogoHandy.Request
				{
					iIdEmpresa = empresa,
					vchTipo = "UNIT",
					vchCodigo = code,
					vchDescripcion = GetString(s, "description"),
					nvchJsonRaw = TruncateRaw(s)
				});
				if (r.bResult) upserts++;
			}
			return (list.Count, upserts, 0, $"{list.Count} leídos / {upserts} upsert (1 pág)");
		}, detalle, counters, ct);

		// promotion / creditNote / scheduledVisit: 0 filas o 404 → limpia fase 3

		// Distancia: Handy exige rango ≤ 7 días (422 si se pasa). Trocear en ventanas de 6 días.
		var distOk = await RunResourceAsync(empresa, "distanceTravelled", async () =>
		{
			var users = await _handy.FetchAllAsync(baseUrl, token, "user", "users", CatalogQuery(), ct);
			var upserts = 0;
			var leidos = 0;
			var avisos422 = 0;
			// Backfill de distancia acotado (28 días ≈ 5 trozos); incremental usa cursor.
			var (dStart, dEnd) = await ResolveWindowAsync(empresa, "distanceTravelled", Math.Min(backfillDays, 28), fullBackfill);
			const int maxSliceDays = 6; // margen bajo el tope Handy de 7

			foreach (var u in users.Take(50))
			{
				var uid = GetLong(u, "id");
				if (uid <= 0) continue;
				var path = $"user/{uid}/distanceTravelled";
				var cursor = dStart;
				while (cursor < dEnd)
				{
					var sliceEnd = cursor.AddDays(maxSliceDays);
					if (sliceEnd > dEnd) sliceEnd = dEnd;
					try
					{
						var rows = await _handy.FetchAllAsync(baseUrl, token, path, "",
							DateQuery(cursor, sliceEnd, "date"), ct);
						leidos += rows.Count;
						foreach (var row in rows)
						{
							var km = FirstNonZero(GetDecimal(row, "distance"), GetDecimal(row, "kilometers"), GetDecimal(row, "km"));
							var fecha = GetDate(row, "date") ?? GetDate(row, "day") ?? cursor.Date;
							var r = await _repo.spSaveUsuarioDistanciaDiaria(new spSaveUsuarioDistanciaDiaria.Request
							{
								iIdEmpresa = empresa,
								biIdHandyUsuario = uid,
								dtFecha = fecha.Date,
								dcKmRecorridos = km
							});
							if (r.bResult) upserts++;
						}
					}
					catch (HandyApiException ex) when (ex.StatusCode == 422)
					{
						// 422 de negocio (rango): avisar y seguir; no marca el recurso como fallido
						avisos422++;
						_logger.LogWarning("distanceTravelled user {UserId} {From}..{To}: {Msg}",
							uid, cursor, sliceEnd, ex.Message);
					}

					cursor = sliceEnd;
				}
			}

			return (leidos, upserts, 0,
				$"{leidos} leídos / {upserts} upsert" + (avisos422 > 0 ? $" / avisos422={avisos422}" : string.Empty));
		}, detalle, counters, ct);
		if (distOk) await AdvanceCursorAsync(empresa, "distanceTravelled", DateTime.UtcNow);

		// Entregas por usuario (muestra)
		await RunResourceAsync(empresa, "deliveries", async () =>
		{
			var users = await _handy.FetchAllAsync(baseUrl, token, "user", "users", CatalogQuery(), ct);
			var upserts = 0;
			var leidos = 0;
			var (eStart, eEnd) = await ResolveWindowAsync(empresa, "deliveries", Math.Min(backfillDays, 30), fullBackfill);
			foreach (var u in users.Take(30))
			{
				var uid = GetLong(u, "id");
				if (uid <= 0) continue;
				var rows = await _handy.FetchAllAsync(baseUrl, token, $"user/{uid}/deliveries", "deliveries",
					DateQuery(eStart, eEnd, "dateCreated"), ct);
				leidos += rows.Count;
				foreach (var d in rows)
				{
					var r = await _repo.spSaveEntregaHandy(new spSaveEntregaHandy.Request
					{
						iIdEmpresa = empresa,
						biIdHandy = GetLong(d, "id"),
						biIdHandyUsuario = uid,
						biIdHandyPedido = FirstNonZeroLong(GetNestedLong(d, "salesOrder", "id"), GetLong(d, "salesOrderId")),
						dtRegistroUtc = GetDate(d, "dateCreated") ?? GetDate(d, "mobileDateCreated"),
						nvchJsonRaw = TruncateRaw(d)
					});
					if (r.bResult) upserts++;
				}
			}
			return (leidos, upserts, 0, $"{leidos} leídos / {upserts} upsert");
		}, detalle, counters, ct);
	}

	/// <summary>
	/// Sincroniza pedidos por ventanas de 7 días en backfill (avanza cursor por tramo) o una sola ventana incremental.
	/// </summary>
	private async Task<bool> SyncSalesOrdersWindowedAsync(
		int empresa,
		string baseUrl,
		string token,
		int backfillDays,
		bool forceFull,
		StringBuilder detalle,
		SyncCounters counters,
		CancellationToken ct)
	{
		var (winStart, winEnd) = await ResolveWindowAsync(empresa, "salesOrder", backfillDays, forceFull);
		// Siempre trocea ventanas largas (evita timeout/cancelación a mitad de un año de pedidos).
		var totalDays = Math.Max(1, (int)Math.Ceiling((winEnd - winStart).TotalDays));
		var sliceDays = totalDays > 7 ? 7 : totalDays;
		var cursor = winStart;
		var allOk = true;

		while (cursor < winEnd)
		{
			var sliceEnd = cursor.AddDays(sliceDays);
			if (sliceEnd > winEnd) sliceEnd = winEnd;

			var sliceLabel = $"{cursor:yyyy-MM-dd}..{sliceEnd:yyyy-MM-dd}";
			var ok = await RunResourceAsync(empresa, "salesOrder", async () =>
			{
				var list = await _handy.FetchAllAsync(baseUrl, token, "salesOrder", "salesOrders",
					DateQuery(cursor, sliceEnd, "dateCreated"), ct);
				var upserts = 0;
				var errors = 0;
				foreach (var so in list)
				{
					if (await UpsertSalesOrderAsync(empresa, so)) upserts++;
					else errors++;
				}

				return (list.Count, upserts, errors, $"[{sliceLabel}] {list.Count} leídos / {upserts} upsert / {errors} err");
			}, detalle, counters, ct);

			if (!ok)
			{
				allOk = false;
				break;
			}

			await AdvanceCursorAsync(empresa, "salesOrder", sliceEnd);
			cursor = sliceEnd;
		}

		return allOk;
	}

	/// <summary>Persiste un pedido Handy + detalle (motivos merma/devolución y productos embebidos).</summary>
	private async Task<bool> UpsertSalesOrderAsync(int empresa, JsonElement so)
	{
		var id = GetLong(so, "id");
		if (id <= 0) return false;

		var items = new List<DTPedidoDetalle>();
		if (so.TryGetProperty("items", out var itemsEl) && itemsEl.ValueKind == JsonValueKind.Array)
		{
			foreach (var it in itemsEl.EnumerateArray())
			{
				var isReturn = GetBool(it, "isReturn", false);
				var motivoHandyId = GetNestedLong(it, "returnReason", "id");
				var motivoLocalId = 0;
				if (motivoHandyId > 0)
				{
					var tipo = InferReturnType(GetNestedString(it, "returnReason", "description"));
					var mr = await _repo.spSaveMotivoDevolucion(new spSaveMotivoDevolucion.Request
					{
						iIdEmpresa = empresa,
						biIdHandy = motivoHandyId,
						vchDescripcion = GetNestedString(it, "returnReason", "description"),
						vchTipo = tipo,
						bEnabled = true
					});
					if (mr.bResult) motivoLocalId = mr.iIdMotivoDevolucion;
				}

				var prodId = GetNestedLong(it, "product", "id");
				if (prodId > 0)
				{
					var famId = GetNestedLong(GetNested(it, "product"), "family", "id");
					if (famId > 0)
					{
						await _repo.spSaveFamiliaProducto(new spSaveFamiliaProducto.Request
						{
							iIdEmpresa = empresa,
							biIdHandy = famId,
							vchDescripcion = GetNestedString(GetNested(it, "product"), "family", "description"),
							bEnabled = true
						});
					}

					var codigo = GetNestedString(it, "product", "code");
					var desc = GetNestedString(it, "product", "description");
					var pr = await _repo.spSaveProducto(new spSaveProducto.Request
					{
						iIdEmpresa = empresa,
						biIdHandy = prodId,
						vchCodigo = codigo,
						vchDescripcion = desc,
						biIdHandyCat = GetNestedLong(GetNested(it, "product"), "category", "id"),
						biIdHandyFam = famId,
						bEnabled = true
					});
					if (pr.bResult)
					{
						await TrySaveProductoAtributoAsync(empresa, pr.iIdProducto, codigo, desc);
					}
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
					iIdMotivoDevolucion = motivoLocalId
				});
			}
		}

		var salesType = NormalizeSalesType(FirstNonEmpty(
			GetString(so, "salesType"),
			GetNestedString(so, "salesType", "name"),
			GetNestedString(so, "salesType", "description"),
			InferSalesType(so, items)));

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

		return r.bResult;
	}

	/// <summary>
	/// Infere litros/sabor desde código/descripción Handy (Handy no expone litros) y los guarda en ProductoAtributo.
	/// </summary>
	private async Task TrySaveProductoAtributoAsync(int empresa, int iIdProducto, string codigo, string descripcion)
	{
		if (iIdProducto <= 0) return;
		var (litros, presentacion, sabor) = InferProductoAtributos(codigo, descripcion);
		if (litros <= 0 && string.IsNullOrWhiteSpace(sabor)) return;

		try
		{
			await _repo.spSaveProductoAtributo(new spSaveProductoAtributo.Request
			{
				iIdEmpresa = empresa,
				iIdProducto = iIdProducto,
				vchSabor = sabor,
				vchPresentacion = presentacion,
				dcLitrosPorUnidad = litros,
				bTemporada = false
			});
		}
		catch (Exception ex)
		{
			// SP puede no existir aún si no se aplicó 06_*; no tumba el sync.
			_logger.LogWarning(ex, "No se pudo guardar ProductoAtributo para iIdProducto={Id}", iIdProducto);
		}
	}

	/// <summary>Ejecuta un recurso y registra SyncEjecucion; retorna false si hubo excepción o errores de upsert.</summary>
	private async Task<bool> RunResourceAsync(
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
			if (errores == 0)
			{
				counters.Ok++;
				return true;
			}

			counters.Err++;
			return false;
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
			return false;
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
		var intendedStart = end.AddDays(-backfillDays);
		var cursorKey = $"HANDY_CURSOR_{recurso.ToUpperInvariant()}";
		var raw = await GetCfgAsync(empresa, cursorKey);
		var hasCursor = DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var cursor)
			&& cursor > DateTime.Parse("2000-01-01");

		if (forceFull)
		{
			// Reanuda backfill a medias (p. ej. cancelación previa) si el cursor ya avanzó dentro de la ventana.
			if (hasCursor && cursor > intendedStart && cursor < end.AddMinutes(-5))
			{
				return (cursor, end);
			}

			return (intendedStart, end);
		}

		if (hasCursor)
		{
			return (cursor.AddMinutes(-15), end);
		}

		return (intendedStart, end);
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

	/// <summary>Query de catálogo completo (sin filtro de fechas).</summary>
	private static Dictionary<string, string?> CatalogQuery() => new()
	{
		["page"] = "1",
		["max"] = "100",
		["order"] = "asc",
		["sort"] = "id"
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

	/// <summary>
	/// Mapea etiquetas Handy (español/inglés) a códigos que usan los SP del dashboard.
	/// </summary>
	private static string NormalizeSalesType(string raw)
	{
		var v = (raw ?? string.Empty).Trim();
		if (v.Length == 0) return "PRESALE";

		var key = v.Replace(" ", "", StringComparison.Ordinal).Replace("-", "", StringComparison.Ordinal).ToUpperInvariant();
		if (key is "ROUTESALE" or "VENTAENRUTA" or "VENTARUTA") return "ROUTESALE";
		if (key is "PRESALE" or "PREVENTA" or "PRESALEORDER") return "PRESALE";
		if (key is "RETURNSALE" or "DEVOLUCION" or "DEVOLUCIÓN" or "RETURN") return "RETURNSALE";

		if (v.Contains("ruta", StringComparison.OrdinalIgnoreCase)) return "ROUTESALE";
		if (v.Contains("prevent", StringComparison.OrdinalIgnoreCase)) return "PRESALE";
		if (v.Contains("devolv", StringComparison.OrdinalIgnoreCase) || v.Contains("return", StringComparison.OrdinalIgnoreCase))
		{
			return "RETURNSALE";
		}

		return v.ToUpperInvariant() switch
		{
			"PRESALE" or "ROUTESALE" or "RETURNSALE" => v.ToUpperInvariant(),
			_ => v // conserva valor; el SP de dashboard espera los tres códigos canónicos
		};
	}

	private static string InferReturnType(string description)
	{
		var d = (description ?? string.Empty).ToLowerInvariant();
		if (d.Contains("merma") || d.Contains("ullage") || d.Contains("caduc")
			|| d.Contains("descomp") || d.Contains("roto") || d.Contains("dañ") || d.Contains("danad")
			|| d.Contains("derram") || d.Contains("quebr"))
		{
			return "ullage";
		}

		return "return";
	}

	/// <summary>
	/// Extrae litros, presentación y sabor desde textos Handy (ej. "Agua Jamaica 1L", "Agua Horchata 1/2L", "A1/4 L Agua De Cuartito").
	/// Evalúa primero fracciones (1/2L = 500 ml = 0.5 L, 1/4 L) antes de enteros para evitar leer el denominador como litros.
	/// </summary>
	internal static (decimal litros, string presentacion, string sabor) InferProductoAtributos(string codigo, string descripcion)
	{
		var text = $"{codigo} {descripcion}";
		decimal litros = 0;
		var presentacion = string.Empty;

		var esCuartitoCaja = text.Contains("cuartito", StringComparison.OrdinalIgnoreCase)
			|| Regex.IsMatch(text, @"\b1\s*/\s*4\s*l\b", RegexOptions.IgnoreCase);

		var frac = Regex.Match(text, @"\b(\d+)\s*/\s*(\d+)\s*l(?:itro)?s?\b", RegexOptions.IgnoreCase);
		var ml = Regex.Match(text, @"(\d+(?:[.,]\d+)?)\s*ml\b", RegexOptions.IgnoreCase);

		if (esCuartitoCaja)
		{
			// A1/4 L ("Agua De Cuartito") se vende por CAJA en Handy (~12 botellas de 250 ml = 3.0 L).
			litros = 3.0m;
			presentacion = "Caja 1/4 L";
		}
		else if (frac.Success
			&& decimal.TryParse(frac.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var num)
			&& decimal.TryParse(frac.Groups[2].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var den)
			&& den > 0)
		{
			litros = Math.Round(num / den, 4);
			presentacion = litros == 0.5m ? "500 ml" : $"{num}/{den} L";
		}
		else if (ml.Success
			&& decimal.TryParse(ml.Groups[1].Value.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var mlVal))
		{
			litros = mlVal / 1000m;
			presentacion = $"{ml.Groups[1].Value} ml";
		}
		else
		{
			var lt = Regex.Match(text, @"(?<![/\d])(\d+(?:[.,]\d+)?)\s*l(?:itro)?s?\b", RegexOptions.IgnoreCase);
			if (lt.Success
				&& decimal.TryParse(lt.Groups[1].Value.Replace(',', '.'), NumberStyles.Any, CultureInfo.InvariantCulture, out var ltVal))
			{
				litros = ltVal;
				presentacion = $"{lt.Groups[1].Value} L";
			}
		}

		var sabor = descripcion ?? string.Empty;
		sabor = Regex.Replace(sabor, @"^\s*agua\s+(?:de\s+)?", "", RegexOptions.IgnoreCase).Trim();
		sabor = Regex.Replace(sabor, @"\b\d+\s*/\s*\d+\s*l(?:itro)?s?\b", "", RegexOptions.IgnoreCase).Trim();
		sabor = Regex.Replace(sabor, @"\b\d+(?:[.,]\d+)?\s*(?:ml|l(?:itro)?s?)\b", "", RegexOptions.IgnoreCase).Trim();
		if (esCuartitoCaja && (string.IsNullOrWhiteSpace(sabor) || sabor.Equals("Cuartito", StringComparison.OrdinalIgnoreCase)))
		{
			sabor = "Cuartito (Caja)";
		}

		if (sabor.Length > 80) sabor = sabor[..80];

		return (litros, presentacion, sabor);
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

	private static decimal FirstNonZero(params decimal[] values) =>
		values.FirstOrDefault(v => v != 0);

	private static long FirstNonZeroLong(params long[] values) =>
		values.FirstOrDefault(v => v != 0);

	/// <summary>Guarda JSON crudo acotado para no hinchar el espejo.</summary>
	private static string TruncateRaw(JsonElement el)
	{
		try
		{
			var raw = el.GetRawText();
			return raw.Length <= 8000 ? raw : raw[..8000];
		}
		catch
		{
			return string.Empty;
		}
	}
}
