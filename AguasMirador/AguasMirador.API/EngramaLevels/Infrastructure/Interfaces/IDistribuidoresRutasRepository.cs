using AguasMirador.API.EngramaLevels.Infrastructure.Entity;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Interfaces
{
	/// <summary>
	/// Contrato de acceso a datos para el módulo Distribuidores y Rutas (esquema TAMIA).
	/// </summary>
	public interface IDistribuidoresRutasRepository
	{
		/// <summary>Ejecuta TAMIA.spGetDistribuidoresResumen.</summary>
		Task<IEnumerable<spGetDistribuidoresResumen.Result>> spGetDistribuidoresResumen(spGetDistribuidoresResumen.Request model);

		/// <summary>Ejecuta TAMIA.spGetDistribuidorPerfil.</summary>
		Task<IEnumerable<spGetDistribuidorPerfil.Result>> spGetDistribuidorPerfil(spGetDistribuidorPerfil.Request model);

		/// <summary>Ejecuta TAMIA.spGetDistribuidorRutaItinerario.</summary>
		Task<IEnumerable<spGetDistribuidorRutaItinerario.Result>> spGetDistribuidorRutaItinerario(spGetDistribuidorRutaItinerario.Request model);

		/// <summary>Ejecuta TAMIA.spGetDistribuidorCartera.</summary>
		Task<IEnumerable<spGetDistribuidorCartera.Result>> spGetDistribuidorCartera(spGetDistribuidorCartera.Request model);
	}
}
