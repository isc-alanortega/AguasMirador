using EngramaCoreStandar.Dapper;
using EngramaCoreStandar.Extensions;

using AguasMirador.API.EngramaLevels.Infrastructure.Entity;
using AguasMirador.API.EngramaLevels.Infrastructure.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Repository
{
	/// <summary>
	/// Repositorio Engrama para SPs del esquema TAMIA (Dashboard, IA, Sync Handy).
	/// </summary>
	public class DashboardInteligenciaRepository : IDashboardInteligenciaRepository
	{
		/// <summary>Esquema SQL Server donde viven tablas/SPs/UDTTs TAMIA.</summary>
		private const string SchemaTamia = "TAMIA";

		private readonly IDapperManagerHelper _managerHelper;

		/// <summary>
		/// Inicializa el repositorio con el helper Dapper Engrama.
		/// </summary>
		public DashboardInteligenciaRepository(IDapperManagerHelper managerHelper)
		{
			_managerHelper = managerHelper;
		}

		/// <inheritdoc />
		public async Task<IEnumerable<spGetDashboardEstadoGeneral.Result>> spGetDashboardEstadoGeneral(
			spGetDashboardEstadoGeneral.Request model)
		{
			var respuesta = await _managerHelper
				.GetAllAsync<spGetDashboardEstadoGeneral.Result, spGetDashboardEstadoGeneral.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (respuesta.Ok)
			{
				return respuesta.Data;
			}

			return new List<spGetDashboardEstadoGeneral.Result>
			{
				new() { bResult = false, vchMessage = respuesta.Msg }
			};
		}

		/// <inheritdoc />
		public async Task<IEnumerable<spGetMetricasMercadoYMerma.Result>> spGetMetricasMercadoYMerma(
			spGetMetricasMercadoYMerma.Request model)
		{
			var respuesta = await _managerHelper
				.GetAllAsync<spGetMetricasMercadoYMerma.Result, spGetMetricasMercadoYMerma.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (respuesta.Ok)
			{
				return respuesta.Data;
			}

			return new List<spGetMetricasMercadoYMerma.Result>
			{
				new() { bResult = false, vchMessage = respuesta.Msg }
			};
		}

		/// <inheritdoc />
		public async Task<IEnumerable<spGetDesempenoVendedoresRutas.Result>> spGetDesempenoVendedoresRutas(
			spGetDesempenoVendedoresRutas.Request model)
		{
			var respuesta = await _managerHelper
				.GetAllAsync<spGetDesempenoVendedoresRutas.Result, spGetDesempenoVendedoresRutas.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (respuesta.Ok)
			{
				return respuesta.Data;
			}

			return new List<spGetDesempenoVendedoresRutas.Result>
			{
				new() { bResult = false, vchMessage = respuesta.Msg }
			};
		}

		/// <inheritdoc />
		public async Task<IEnumerable<spGetClientesCrecimiento.Result>> spGetClientesCrecimiento(
			spGetClientesCrecimiento.Request model)
		{
			var respuesta = await _managerHelper
				.GetAllAsync<spGetClientesCrecimiento.Result, spGetClientesCrecimiento.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (respuesta.Ok)
			{
				return respuesta.Data;
			}

			return new List<spGetClientesCrecimiento.Result>
			{
				new() { bResult = false, vchMessage = respuesta.Msg }
			};
		}

		/// <inheritdoc />
		public async Task<IEnumerable<spGetProductoDetalle.Result>> spGetProductoDetalle(
			spGetProductoDetalle.Request model)
		{
			var respuesta = await _managerHelper
				.GetAllAsync<spGetProductoDetalle.Result, spGetProductoDetalle.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (respuesta.Ok)
			{
				return respuesta.Data;
			}

			return new List<spGetProductoDetalle.Result>
			{
				new() { bResult = false, vchMessage = respuesta.Msg }
			};
		}

		/// <inheritdoc />
		public async Task<IEnumerable<spGetRutaDetalle.Result>> spGetRutaDetalle(
			spGetRutaDetalle.Request model)
		{
			var respuesta = await _managerHelper
				.GetAllAsync<spGetRutaDetalle.Result, spGetRutaDetalle.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (respuesta.Ok)
			{
				return respuesta.Data;
			}

			return new List<spGetRutaDetalle.Result>
			{
				new() { bResult = false, vchMessage = respuesta.Msg }
			};
		}

		/// <inheritdoc />
		public async Task<IEnumerable<spGetPedidoTicket.Result>> spGetPedidoTicket(
			spGetPedidoTicket.Request model)
		{
			var respuesta = await _managerHelper
				.GetAllAsync<spGetPedidoTicket.Result, spGetPedidoTicket.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (respuesta.Ok)
			{
				return respuesta.Data;
			}

			return new List<spGetPedidoTicket.Result>
			{
				new() { bResult = false, vchMessage = respuesta.Msg }
			};
		}

		/// <inheritdoc />
		public async Task<IEnumerable<spGetClienteDetalle.Result>> spGetClienteDetalle(
			spGetClienteDetalle.Request model)
		{
			var respuesta = await _managerHelper
				.GetAllAsync<spGetClienteDetalle.Result, spGetClienteDetalle.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (respuesta.Ok)
			{
				return respuesta.Data;
			}

			return new List<spGetClienteDetalle.Result>
			{
				new() { bResult = false, vchMessage = respuesta.Msg }
			};
		}

		/// <inheritdoc />
		public async Task<IEnumerable<spGetMotivoSinVentaDetalle.Result>> spGetMotivoSinVentaDetalle(
			spGetMotivoSinVentaDetalle.Request model)
		{
			var respuesta = await _managerHelper
				.GetAllAsync<spGetMotivoSinVentaDetalle.Result, spGetMotivoSinVentaDetalle.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (respuesta.Ok)
			{
				return respuesta.Data;
			}

			return new List<spGetMotivoSinVentaDetalle.Result>
			{
				new() { bResult = false, vchMessage = respuesta.Msg }
			};
		}

		/// <inheritdoc />
		public async Task<IEnumerable<spGetClientesPareto.Result>> spGetClientesPareto(
			spGetClientesPareto.Request model)
		{
			var respuesta = await _managerHelper
				.GetAllAsync<spGetClientesPareto.Result, spGetClientesPareto.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (respuesta.Ok)
			{
				return respuesta.Data;
			}

			return new List<spGetClientesPareto.Result>
			{
				new() { bResult = false, vchMessage = respuesta.Msg }
			};
		}

		/// <inheritdoc />
		public async Task<IEnumerable<spGetResumenOperativoMedioDia.Result>> spGetResumenOperativoMedioDia(
			spGetResumenOperativoMedioDia.Request model)
		{
			var respuesta = await _managerHelper
				.GetAllAsync<spGetResumenOperativoMedioDia.Result, spGetResumenOperativoMedioDia.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (respuesta.Ok)
			{
				return respuesta.Data;
			}

			return new List<spGetResumenOperativoMedioDia.Result>
			{
				new() { bResult = false, vchMessage = respuesta.Msg }
			};
		}

		/// <inheritdoc />
		public async Task<IEnumerable<spGetAnalisisIACache.Result>> spGetAnalisisIACache(
			spGetAnalisisIACache.Request model)
		{
			var respuesta = await _managerHelper
				.GetAllAsync<spGetAnalisisIACache.Result, spGetAnalisisIACache.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (respuesta.Ok)
			{
				return respuesta.Data;
			}

			return new List<spGetAnalisisIACache.Result>
			{
				new() { bResult = false, vchMessage = respuesta.Msg }
			};
		}

		/// <inheritdoc />
		public async Task<spSaveAnalisisIACache.Result> spSaveAnalisisIACache(spSaveAnalisisIACache.Request model)
		{
			// TVP @Hallazgos → GetWithListAsync (1 fila con iIdAnalisisIACache)
			var result = await _managerHelper
				.GetWithListAsync<spSaveAnalisisIACache.Result, spSaveAnalisisIACache.Request>(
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
		public async Task<spSaveHandySyncCursor.Result> spSaveHandySyncCursor(spSaveHandySyncCursor.Request model)
		{
			var result = await _managerHelper
				.GetAsync<spSaveHandySyncCursor.Result, spSaveHandySyncCursor.Request>(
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
	}
}
