using EngramaCoreStandar.Dapper;

using AguasMirador.API.EngramaLevels.Infrastructure.Entity;
using AguasMirador.API.EngramaLevels.Infrastructure.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Repository
{
	/// <summary>
	/// Repositorio Engrama para los procedimientos almacenados del módulo Distribuidores y Rutas en TAMIA.
	/// </summary>
	public class DistribuidoresRutasRepository : IDistribuidoresRutasRepository
	{
		private const string SchemaTamia = "TAMIA";
		private readonly IDapperManagerHelper _managerHelper;

		/// <summary>
		/// Inicializa el repositorio con IDapperManagerHelper (estándar EngramaCoreStandar).
		/// </summary>
		public DistribuidoresRutasRepository(IDapperManagerHelper managerHelper)
		{
			_managerHelper = managerHelper;
		}

		/// <inheritdoc />
		public async Task<IEnumerable<spGetDistribuidoresResumen.Result>> spGetDistribuidoresResumen(
			spGetDistribuidoresResumen.Request model)
		{
			var respuesta = await _managerHelper
				.GetAllAsync<spGetDistribuidoresResumen.Result, spGetDistribuidoresResumen.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (respuesta.Ok)
			{
				return respuesta.Data;
			}

			return new List<spGetDistribuidoresResumen.Result>
			{
				new() { bResult = false, vchMessage = respuesta.Msg }
			};
		}

		/// <inheritdoc />
		public async Task<IEnumerable<spGetDistribuidorPerfil.Result>> spGetDistribuidorPerfil(
			spGetDistribuidorPerfil.Request model)
		{
			var respuesta = await _managerHelper
				.GetAllAsync<spGetDistribuidorPerfil.Result, spGetDistribuidorPerfil.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (respuesta.Ok)
			{
				return respuesta.Data;
			}

			return new List<spGetDistribuidorPerfil.Result>
			{
				new() { bResult = false, vchMessage = respuesta.Msg }
			};
		}

		/// <inheritdoc />
		public async Task<IEnumerable<spGetDistribuidorRutaItinerario.Result>> spGetDistribuidorRutaItinerario(
			spGetDistribuidorRutaItinerario.Request model)
		{
			var respuesta = await _managerHelper
				.GetAllAsync<spGetDistribuidorRutaItinerario.Result, spGetDistribuidorRutaItinerario.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (respuesta.Ok)
			{
				return respuesta.Data;
			}

			return new List<spGetDistribuidorRutaItinerario.Result>
			{
				new() { bResult = false, vchMessage = respuesta.Msg }
			};
		}

		/// <inheritdoc />
		public async Task<IEnumerable<spGetDistribuidorCartera.Result>> spGetDistribuidorCartera(
			spGetDistribuidorCartera.Request model)
		{
			var respuesta = await _managerHelper
				.GetAllAsync<spGetDistribuidorCartera.Result, spGetDistribuidorCartera.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (respuesta.Ok)
			{
				return respuesta.Data;
			}

			return new List<spGetDistribuidorCartera.Result>
			{
				new() { bResult = false, vchMessage = respuesta.Msg }
			};
		}
	}
}
