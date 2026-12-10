using EngramaCoreStandar.Dapper;
using EngramaCoreStandar.Extensions;

using AguasMirador.API.EngramaLevels.Infrastructure.Entity;
using AguasMirador.API.EngramaLevels.Infrastructure.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Repository
{
	/// <summary>
	/// Repositorio Engrama para SPs del esquema TAIMA (Dashboard, IA, Sync Handy).
	/// </summary>
	public class DashboardInteligenciaRepository : IDashboardInteligenciaRepository
	{
		/// <summary>Esquema SQL Server donde viven tablas/SPs/UDTTs TAIMA.</summary>
		private const string SchemaTaima = "TAIMA";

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
					model, connectionString: null, shema: SchemaTaima);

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
					model, connectionString: null, shema: SchemaTaima);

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
					model, connectionString: null, shema: SchemaTaima);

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
		public async Task<IEnumerable<spGetResumenOperativoMedioDia.Result>> spGetResumenOperativoMedioDia(
			spGetResumenOperativoMedioDia.Request model)
		{
			var respuesta = await _managerHelper
				.GetAllAsync<spGetResumenOperativoMedioDia.Result, spGetResumenOperativoMedioDia.Request>(
					model, connectionString: null, shema: SchemaTaima);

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
					model, connectionString: null, shema: SchemaTaima);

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
					model, connectionString: null, shema: SchemaTaima);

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
					model, connectionString: null, shema: SchemaTaima);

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
