using EngramaCoreStandar.Dapper;
using EngramaCoreStandar.Extensions;

using AguasMirador.API.EngramaLevels.Infrastructure.Entity;
using AguasMirador.API.EngramaLevels.Infrastructure.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Repository
{
	/// <summary>
	/// Repositorio Engrama de la sincronización Handy (esquema TAMIA). Solo invoca SPs vía <see cref="IDapperManagerHelper"/>.
	/// </summary>
	public class HandySyncRepository : IHandySyncRepository
	{
		/// <summary>Esquema SQL Server donde viven tablas/SPs/UDTTs TAMIA.</summary>
		private const string SchemaTamia = "TAMIA";

		private readonly IDapperManagerHelper _managerHelper;

		/// <summary>Inicializa el repositorio con el helper Dapper Engrama.</summary>
		public HandySyncRepository(IDapperManagerHelper managerHelper)
		{
			_managerHelper = managerHelper;
		}

		/// <inheritdoc />
		public async Task<spSaveCfgParametro.Result> spSaveCfgParametro(spSaveCfgParametro.Request model)
		{
			var result = await _managerHelper
				.GetAsync<spSaveCfgParametro.Result, spSaveCfgParametro.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (result.Ok)
			{
				return result.Data;
			}

			return new()
			{
				bResult = false,
				vchMessage = $"[{(result.Ex.NotNull() ? result.Ex.Message : string.Empty)}] - [{result.Msg}]"
			};
		}

		/// <inheritdoc />
		public async Task<spGetCfgParametro.Result> spGetCfgParametro(spGetCfgParametro.Request model)
		{
			var result = await _managerHelper
				.GetAsync<spGetCfgParametro.Result, spGetCfgParametro.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (result.Ok)
			{
				return result.Data;
			}

			return new()
			{
				bResult = false,
				vchMessage = $"[{(result.Ex.NotNull() ? result.Ex.Message : string.Empty)}] - [{result.Msg}]"
			};
		}

		/// <inheritdoc />
		public async Task<spGetHandySyncEstado.Result> spGetHandySyncEstado(spGetHandySyncEstado.Request model)
		{
			var result = await _managerHelper
				.GetAsync<spGetHandySyncEstado.Result, spGetHandySyncEstado.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (result.Ok)
			{
				return result.Data;
			}

			return new()
			{
				bResult = false,
				vchMessage = $"[{(result.Ex.NotNull() ? result.Ex.Message : string.Empty)}] - [{result.Msg}]"
			};
		}

		/// <inheritdoc />
		public async Task<spSaveUsuario.Result> spSaveUsuario(spSaveUsuario.Request model)
		{
			var result = await _managerHelper
				.GetAsync<spSaveUsuario.Result, spSaveUsuario.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (result.Ok)
			{
				return result.Data;
			}

			return new()
			{
				bResult = false,
				vchMessage = $"[{(result.Ex.NotNull() ? result.Ex.Message : string.Empty)}] - [{result.Msg}]"
			};
		}

		/// <inheritdoc />
		public async Task<spSaveProducto.Result> spSaveProducto(spSaveProducto.Request model)
		{
			var result = await _managerHelper
				.GetAsync<spSaveProducto.Result, spSaveProducto.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (result.Ok)
			{
				return result.Data;
			}

			return new()
			{
				bResult = false,
				vchMessage = $"[{(result.Ex.NotNull() ? result.Ex.Message : string.Empty)}] - [{result.Msg}]"
			};
		}

		/// <inheritdoc />
		public async Task<spSaveCliente.Result> spSaveCliente(spSaveCliente.Request model)
		{
			var result = await _managerHelper
				.GetAsync<spSaveCliente.Result, spSaveCliente.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (result.Ok)
			{
				return result.Data;
			}

			return new()
			{
				bResult = false,
				vchMessage = $"[{(result.Ex.NotNull() ? result.Ex.Message : string.Empty)}] - [{result.Msg}]"
			};
		}

		/// <inheritdoc />
		public async Task<spSaveRuta.Result> spSaveRuta(spSaveRuta.Request model)
		{
			var result = await _managerHelper
				.GetAsync<spSaveRuta.Result, spSaveRuta.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (result.Ok)
			{
				return result.Data;
			}

			return new()
			{
				bResult = false,
				vchMessage = $"[{(result.Ex.NotNull() ? result.Ex.Message : string.Empty)}] - [{result.Msg}]"
			};
		}

		/// <inheritdoc />
		public async Task<spSavePedido.Result> spSavePedido(spSavePedido.Request model)
		{
			// TVP @Detalle → GetWithListAsync (1 fila con iIdPedido)
			var result = await _managerHelper
				.GetWithListAsync<spSavePedido.Result, spSavePedido.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (result.Ok)
			{
				return result.Data;
			}

			return new()
			{
				bResult = false,
				vchMessage = $"[{(result.Ex.NotNull() ? result.Ex.Message : string.Empty)}] - [{result.Msg}]"
			};
		}

		/// <inheritdoc />
		public async Task<spSaveCobranza.Result> spSaveCobranza(spSaveCobranza.Request model)
		{
			var result = await _managerHelper
				.GetAsync<spSaveCobranza.Result, spSaveCobranza.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (result.Ok)
			{
				return result.Data;
			}

			return new()
			{
				bResult = false,
				vchMessage = $"[{(result.Ex.NotNull() ? result.Ex.Message : string.Empty)}] - [{result.Msg}]"
			};
		}

		/// <inheritdoc />
		public async Task<spSaveVisita.Result> spSaveVisita(spSaveVisita.Request model)
		{
			var result = await _managerHelper
				.GetAsync<spSaveVisita.Result, spSaveVisita.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (result.Ok)
			{
				return result.Data;
			}

			return new()
			{
				bResult = false,
				vchMessage = $"[{(result.Ex.NotNull() ? result.Ex.Message : string.Empty)}] - [{result.Msg}]"
			};
		}

		/// <inheritdoc />
		public async Task<spSaveMotivoDevolucion.Result> spSaveMotivoDevolucion(spSaveMotivoDevolucion.Request model)
		{
			var result = await _managerHelper
				.GetAsync<spSaveMotivoDevolucion.Result, spSaveMotivoDevolucion.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (result.Ok)
			{
				return result.Data;
			}

			return new()
			{
				bResult = false,
				vchMessage = $"[{(result.Ex.NotNull() ? result.Ex.Message : string.Empty)}] - [{result.Msg}]"
			};
		}

		/// <inheritdoc />
		public async Task<spSaveResultadoVisita.Result> spSaveResultadoVisita(spSaveResultadoVisita.Request model)
		{
			var result = await _managerHelper
				.GetAsync<spSaveResultadoVisita.Result, spSaveResultadoVisita.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (result.Ok)
			{
				return result.Data;
			}

			return new()
			{
				bResult = false,
				vchMessage = $"[{(result.Ex.NotNull() ? result.Ex.Message : string.Empty)}] - [{result.Msg}]"
			};
		}

		/// <inheritdoc />
		public async Task<spSaveZona.Result> spSaveZona(spSaveZona.Request model)
		{
			var result = await _managerHelper
				.GetAsync<spSaveZona.Result, spSaveZona.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (result.Ok)
			{
				return result.Data;
			}

			return new()
			{
				bResult = false,
				vchMessage = $"[{(result.Ex.NotNull() ? result.Ex.Message : string.Empty)}] - [{result.Msg}]"
			};
		}

		/// <inheritdoc />
		public async Task<spSaveCategoriaCliente.Result> spSaveCategoriaCliente(spSaveCategoriaCliente.Request model)
		{
			var result = await _managerHelper
				.GetAsync<spSaveCategoriaCliente.Result, spSaveCategoriaCliente.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (result.Ok)
			{
				return result.Data;
			}

			return new()
			{
				bResult = false,
				vchMessage = $"[{(result.Ex.NotNull() ? result.Ex.Message : string.Empty)}] - [{result.Msg}]"
			};
		}

		/// <inheritdoc />
		public async Task<spSaveFamiliaProducto.Result> spSaveFamiliaProducto(spSaveFamiliaProducto.Request model)
		{
			var result = await _managerHelper
				.GetAsync<spSaveFamiliaProducto.Result, spSaveFamiliaProducto.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (result.Ok)
			{
				return result.Data;
			}

			return new()
			{
				bResult = false,
				vchMessage = $"[{(result.Ex.NotNull() ? result.Ex.Message : string.Empty)}] - [{result.Msg}]"
			};
		}

		/// <inheritdoc />
		public async Task<spSaveCategoriaProducto.Result> spSaveCategoriaProducto(spSaveCategoriaProducto.Request model)
		{
			var result = await _managerHelper
				.GetAsync<spSaveCategoriaProducto.Result, spSaveCategoriaProducto.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (result.Ok)
			{
				return result.Data;
			}

			return new()
			{
				bResult = false,
				vchMessage = $"[{(result.Ex.NotNull() ? result.Ex.Message : string.Empty)}] - [{result.Msg}]"
			};
		}

		/// <inheritdoc />
		public async Task<spSaveProductoAtributo.Result> spSaveProductoAtributo(spSaveProductoAtributo.Request model)
		{
			var result = await _managerHelper
				.GetAsync<spSaveProductoAtributo.Result, spSaveProductoAtributo.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (result.Ok)
			{
				return result.Data;
			}

			return new()
			{
				bResult = false,
				vchMessage = $"[{(result.Ex.NotNull() ? result.Ex.Message : string.Empty)}] - [{result.Msg}]"
			};
		}

		/// <inheritdoc />
		public async Task<spSaveSyncEjecucionStart.Result> spSaveSyncEjecucionStart(spSaveSyncEjecucionStart.Request model)
		{
			var result = await _managerHelper
				.GetAsync<spSaveSyncEjecucionStart.Result, spSaveSyncEjecucionStart.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (result.Ok)
			{
				return result.Data;
			}

			return new()
			{
				bResult = false,
				vchMessage = $"[{(result.Ex.NotNull() ? result.Ex.Message : string.Empty)}] - [{result.Msg}]"
			};
		}

		/// <inheritdoc />
		public async Task<spSaveSyncEjecucionEnd.Result> spSaveSyncEjecucionEnd(spSaveSyncEjecucionEnd.Request model)
		{
			var result = await _managerHelper
				.GetAsync<spSaveSyncEjecucionEnd.Result, spSaveSyncEjecucionEnd.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (result.Ok)
			{
				return result.Data;
			}

			return new()
			{
				bResult = false,
				vchMessage = $"[{(result.Ex.NotNull() ? result.Ex.Message : string.Empty)}] - [{result.Msg}]"
			};
		}

		/// <inheritdoc />
		public async Task<spSaveHandyProbeRunStart.Result> spSaveHandyProbeRunStart(spSaveHandyProbeRunStart.Request model)
		{
			var result = await _managerHelper
				.GetAsync<spSaveHandyProbeRunStart.Result, spSaveHandyProbeRunStart.Request>(
					model, connectionString: null, shema: SchemaTamia);
			return result.Ok ? result.Data : new() { bResult = false, vchMessage = result.Msg };
		}

		/// <inheritdoc />
		public async Task<spSaveHandyProbeRunEnd.Result> spSaveHandyProbeRunEnd(spSaveHandyProbeRunEnd.Request model)
		{
			var result = await _managerHelper
				.GetAsync<spSaveHandyProbeRunEnd.Result, spSaveHandyProbeRunEnd.Request>(
					model, connectionString: null, shema: SchemaTamia);
			return result.Ok ? result.Data : new() { bResult = false, vchMessage = result.Msg };
		}

		/// <inheritdoc />
		public async Task<spSaveHandyProbeResult.Result> spSaveHandyProbeResult(spSaveHandyProbeResult.Request model)
		{
			var result = await _managerHelper
				.GetAsync<spSaveHandyProbeResult.Result, spSaveHandyProbeResult.Request>(
					model, connectionString: null, shema: SchemaTamia);
			return result.Ok ? result.Data : new() { bResult = false, vchMessage = result.Msg };
		}

		/// <inheritdoc />
		public async Task<IEnumerable<spGetHandyProbeLastRun.Result>> spGetHandyProbeLastRun(spGetHandyProbeLastRun.Request model)
		{
			var result = await _managerHelper
				.GetAllAsync<spGetHandyProbeLastRun.Result, spGetHandyProbeLastRun.Request>(
					model, connectionString: null, shema: SchemaTamia);
			if (result.Ok)
			{
				return result.Data;
			}

			return new List<spGetHandyProbeLastRun.Result>
			{
				new() { bResult = false, vchMessage = result.Msg, vchTipoRegistro = "RUN" }
			};
		}

		/// <inheritdoc />
		public async Task<spSaveListaPrecio.Result> spSaveListaPrecio(spSaveListaPrecio.Request model)
		{
			var result = await _managerHelper.GetAsync<spSaveListaPrecio.Result, spSaveListaPrecio.Request>(model, connectionString: null, shema: SchemaTamia);
			return result.Ok ? result.Data : new() { bResult = false, vchMessage = result.Msg };
		}

		/// <inheritdoc />
		public async Task<spSavePrecioClienteProducto.Result> spSavePrecioClienteProducto(spSavePrecioClienteProducto.Request model)
		{
			var result = await _managerHelper.GetAsync<spSavePrecioClienteProducto.Result, spSavePrecioClienteProducto.Request>(model, connectionString: null, shema: SchemaTamia);
			return result.Ok ? result.Data : new() { bResult = false, vchMessage = result.Msg };
		}

		/// <inheritdoc />
		public async Task<spSaveMetaVenta.Result> spSaveMetaVenta(spSaveMetaVenta.Request model)
		{
			var result = await _managerHelper.GetAsync<spSaveMetaVenta.Result, spSaveMetaVenta.Request>(model, connectionString: null, shema: SchemaTamia);
			return result.Ok ? result.Data : new() { bResult = false, vchMessage = result.Msg };
		}

		/// <inheritdoc />
		public async Task<spSaveUsuarioDistanciaDiaria.Result> spSaveUsuarioDistanciaDiaria(spSaveUsuarioDistanciaDiaria.Request model)
		{
			var result = await _managerHelper.GetAsync<spSaveUsuarioDistanciaDiaria.Result, spSaveUsuarioDistanciaDiaria.Request>(model, connectionString: null, shema: SchemaTamia);
			return result.Ok ? result.Data : new() { bResult = false, vchMessage = result.Msg };
		}

		/// <inheritdoc />
		public async Task<spSaveInventarioHandy.Result> spSaveInventarioHandy(spSaveInventarioHandy.Request model)
		{
			var result = await _managerHelper.GetAsync<spSaveInventarioHandy.Result, spSaveInventarioHandy.Request>(model, connectionString: null, shema: SchemaTamia);
			return result.Ok ? result.Data : new() { bResult = false, vchMessage = result.Msg };
		}

		/// <inheritdoc />
		public async Task<spClearInventarioHandy.Result> spClearInventarioHandy(spClearInventarioHandy.Request model)
		{
			var result = await _managerHelper.GetAsync<spClearInventarioHandy.Result, spClearInventarioHandy.Request>(model, connectionString: null, shema: SchemaTamia);
			return result.Ok ? result.Data : new() { bResult = false, vchMessage = result.Msg };
		}

		/// <inheritdoc />
		public async Task<spSaveImpuestoHandy.Result> spSaveImpuestoHandy(spSaveImpuestoHandy.Request model)
		{
			var result = await _managerHelper.GetAsync<spSaveImpuestoHandy.Result, spSaveImpuestoHandy.Request>(model, connectionString: null, shema: SchemaTamia);
			return result.Ok ? result.Data : new() { bResult = false, vchMessage = result.Msg };
		}

		/// <inheritdoc />
		public async Task<spSaveSatCatalogoHandy.Result> spSaveSatCatalogoHandy(spSaveSatCatalogoHandy.Request model)
		{
			var result = await _managerHelper.GetAsync<spSaveSatCatalogoHandy.Result, spSaveSatCatalogoHandy.Request>(model, connectionString: null, shema: SchemaTamia);
			return result.Ok ? result.Data : new() { bResult = false, vchMessage = result.Msg };
		}

		/// <inheritdoc />
		public async Task<spSavePedidoConciliacion.Result> spSavePedidoConciliacion(spSavePedidoConciliacion.Request model)
		{
			var result = await _managerHelper.GetAsync<spSavePedidoConciliacion.Result, spSavePedidoConciliacion.Request>(model, connectionString: null, shema: SchemaTamia);
			return result.Ok ? result.Data : new() { bResult = false, vchMessage = result.Msg };
		}

		/// <inheritdoc />
		public async Task<spSaveNotaCreditoHandy.Result> spSaveNotaCreditoHandy(spSaveNotaCreditoHandy.Request model)
		{
			var result = await _managerHelper.GetAsync<spSaveNotaCreditoHandy.Result, spSaveNotaCreditoHandy.Request>(model, connectionString: null, shema: SchemaTamia);
			return result.Ok ? result.Data : new() { bResult = false, vchMessage = result.Msg };
		}

		/// <inheritdoc />
		public async Task<spSavePromocionHandy.Result> spSavePromocionHandy(spSavePromocionHandy.Request model)
		{
			var result = await _managerHelper.GetAsync<spSavePromocionHandy.Result, spSavePromocionHandy.Request>(model, connectionString: null, shema: SchemaTamia);
			return result.Ok ? result.Data : new() { bResult = false, vchMessage = result.Msg };
		}

		/// <inheritdoc />
		public async Task<spSaveEntregaHandy.Result> spSaveEntregaHandy(spSaveEntregaHandy.Request model)
		{
			var result = await _managerHelper.GetAsync<spSaveEntregaHandy.Result, spSaveEntregaHandy.Request>(model, connectionString: null, shema: SchemaTamia);
			return result.Ok ? result.Data : new() { bResult = false, vchMessage = result.Msg };
		}

		/// <inheritdoc />
		public async Task<spSaveVisitaProgramadaHandy.Result> spSaveVisitaProgramadaHandy(spSaveVisitaProgramadaHandy.Request model)
		{
			var result = await _managerHelper.GetAsync<spSaveVisitaProgramadaHandy.Result, spSaveVisitaProgramadaHandy.Request>(model, connectionString: null, shema: SchemaTamia);
			return result.Ok ? result.Data : new() { bResult = false, vchMessage = result.Msg };
		}

		/// <inheritdoc />
		public async Task<spSaveMovimientoInventarioHandy.Result> spSaveMovimientoInventarioHandy(spSaveMovimientoInventarioHandy.Request model)
		{
			var result = await _managerHelper.GetAsync<spSaveMovimientoInventarioHandy.Result, spSaveMovimientoInventarioHandy.Request>(model, connectionString: null, shema: SchemaTamia);
			return result.Ok ? result.Data : new() { bResult = false, vchMessage = result.Msg };
		}
	}
}
