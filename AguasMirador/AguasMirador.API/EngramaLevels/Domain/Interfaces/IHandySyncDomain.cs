using EngramaCoreStandar.Results;

using AguasMirador.Share.DtoModels.HandySync;
using AguasMirador.Share.Objects.HandySync;

namespace AguasMirador.API.EngramaLevels.Domain.Interfaces
{
	/// <summary>
	/// Dominio de configuración de la sincronización Handy (estado y API key).
	/// La orquestación HTTP de la sync vive en <c>IHandySyncOrchestrator</c>, no aquí.
	/// </summary>
	public interface IHandySyncDomain
	{
		/// <summary>Estado de la sync Handy con el token enmascarado.</summary>
		Task<Response<HandySyncEstado>> GetEstado(DtoGetHandySyncEstado postModel);

		/// <summary>Guarda token Bearer, auto-sync y días de backfill en CfgParametro.</summary>
		Task<Response<HandyApiKeyInfo>> SaveApiKey(DtoSaveHandyApiKey postModel);
	}
}
