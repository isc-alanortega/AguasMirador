using EngramaCoreStandar.Dapper;
using EngramaCoreStandar.Extensions;

using AguasMirador.API.EngramaLevels.Infrastructure.Entity;
using AguasMirador.API.EngramaLevels.Infrastructure.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Repository
{
	/// <summary>
	/// Repositorio Engrama para el módulo Clientes en el esquema TAMIA (vía IDapperManagerHelper).
	/// </summary>
	public class ClientesRepository : IClientesRepository
	{
		private const string SchemaTamia = "TAMIA";
		private readonly IDapperManagerHelper _managerHelper;

		/// <summary>
		/// Inicializa el repositorio con IDapperManagerHelper (estándar EngramaCoreStandar).
		/// </summary>
		public ClientesRepository(IDapperManagerHelper managerHelper)
		{
			_managerHelper = managerHelper;
		}

		/// <inheritdoc />
		public async Task<IEnumerable<spGetClientesGaleria.Result>> spGetClientesGaleria(spGetClientesGaleria.Request model)
		{
			var respuesta = await _managerHelper
				.GetAllAsync<spGetClientesGaleria.Result, spGetClientesGaleria.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (respuesta.Ok)
			{
				return respuesta.Data;
			}

			return new List<spGetClientesGaleria.Result>
			{
				new() { bResult = false, vchMessage = respuesta.Msg }
			};
		}

		/// <inheritdoc />
		public async Task<IEnumerable<spGetClienteExpediente.Result>> spGetClienteExpediente(spGetClienteExpediente.Request model)
		{
			var respuesta = await _managerHelper
				.GetAllAsync<spGetClienteExpediente.Result, spGetClienteExpediente.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (respuesta.Ok)
			{
				return respuesta.Data;
			}

			return new List<spGetClienteExpediente.Result>
			{
				new() { bResult = false, vchMessage = respuesta.Msg }
			};
		}

		/// <inheritdoc />
		public async Task<IEnumerable<spGetClienteEvolucionYMix.Result>> spGetClienteEvolucionYMix(spGetClienteEvolucionYMix.Request model)
		{
			var respuesta = await _managerHelper
				.GetAllAsync<spGetClienteEvolucionYMix.Result, spGetClienteEvolucionYMix.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (respuesta.Ok)
			{
				return respuesta.Data;
			}

			return new List<spGetClienteEvolucionYMix.Result>
			{
				new() { bResult = false, vchMessage = respuesta.Msg }
			};
		}

		/// <inheritdoc />
		public async Task<IEnumerable<spGetClienteHistorial.Result>> spGetClienteHistorial(spGetClienteHistorial.Request model)
		{
			var respuesta = await _managerHelper
				.GetAllAsync<spGetClienteHistorial.Result, spGetClienteHistorial.Request>(
					model, connectionString: null, shema: SchemaTamia);

			if (respuesta.Ok)
			{
				return respuesta.Data;
			}

			return new List<spGetClienteHistorial.Result>
			{
				new() { bResult = false, vchMessage = respuesta.Msg }
			};
		}

		/// <inheritdoc />
		public async Task<spSaveClienteGiro.Result> spSaveClienteGiro(spSaveClienteGiro.Request model)
		{
			var result = await _managerHelper
				.GetAsync<spSaveClienteGiro.Result, spSaveClienteGiro.Request>(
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
