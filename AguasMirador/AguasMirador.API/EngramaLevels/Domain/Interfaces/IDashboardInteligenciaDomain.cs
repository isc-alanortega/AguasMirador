using EngramaCoreStandar.Results;

using AguasMirador.Share.DtoModels.DashboardInteligencia;
using AguasMirador.Share.Objects.DashboardInteligencia;

namespace AguasMirador.API.EngramaLevels.Domain.Interfaces
{
	/// <summary>
	/// Orquestación de Dashboard Inteligencia / caché IA / cursor Handy.
	/// </summary>
	public interface IDashboardInteligenciaDomain
	{
		Task<Response<IEnumerable<DashboardEstadoGeneralRow>>> GetEstadoGeneral(DtoGetDashboardFiltro postModel);
		Task<Response<IEnumerable<MetricasMercadoMermaRow>>> GetMetricasMercado(DtoGetDashboardFiltro postModel);
		Task<Response<IEnumerable<DesempenoVendedorRutaRow>>> GetDesempeno(DtoGetDashboardFiltro postModel);
		Task<Response<IEnumerable<ResumenOperativoMedioDia>>> GetResumenOperativo(DtoGetResumenOperativo postModel);
		Task<Response<IEnumerable<AnalisisIACache>>> GetAnalisisIACache(DtoGetAnalisisIACache postModel);
		Task<Response<AnalisisIACache>> SaveAnalisisIACache(DtoSaveAnalisisIACache postModel);
		Task<Response<HandySyncCursor>> SaveHandySyncCursor(DtoSaveHandySyncCursor postModel);
	}
}
