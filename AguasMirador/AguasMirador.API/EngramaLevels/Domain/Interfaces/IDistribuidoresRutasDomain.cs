using EngramaCoreStandar.Results;

using AguasMirador.Share.DtoModels.DistribuidoresRutas;
using AguasMirador.Share.Objects.DistribuidoresRutas;

namespace AguasMirador.API.EngramaLevels.Domain.Interfaces
{
	/// <summary>
	/// Contrato de dominio para el módulo operativo Distribuidores y Rutas.
	/// </summary>
	public interface IDistribuidoresRutasDomain
	{
		/// <summary>Obtiene el directorio resumen de distribuidores activos y sus KPIs.</summary>
		Task<Response<IEnumerable<DistribuidorResumenRow>>> GetResumen(DtoGetDistribuidoresResumen postModel);

		/// <summary>Obtiene el perfil detallado, mix de SKUs/presentaciones, rutas habituales y jornadas de un distribuidor.</summary>
		Task<Response<IEnumerable<DistribuidorPerfilRow>>> GetPerfil(DtoGetDistribuidorPerfil postModel);

		/// <summary>Obtiene el itinerario secuencial (#1..#N) y coordenadas GPS para una ruta habitual o jornada real.</summary>
		Task<Response<IEnumerable<DistribuidorParadaRow>>> GetItinerario(DtoGetDistribuidorRutaItinerario postModel);

		/// <summary>Obtiene la cartera completa de clientes asignados a un distribuidor.</summary>
		Task<Response<IEnumerable<DistribuidorCarteraRow>>> GetCartera(DtoGetDistribuidorCartera postModel);
	}
}
