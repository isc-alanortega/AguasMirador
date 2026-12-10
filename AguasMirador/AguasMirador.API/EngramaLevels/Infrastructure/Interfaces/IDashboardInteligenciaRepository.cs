using AguasMirador.API.EngramaLevels.Infrastructure.Entity;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Interfaces
{
	/// <summary>
	/// Contrato de acceso a SPs del esquema TAIMA para Dashboard / IA / Sync.
	/// </summary>
	public interface IDashboardInteligenciaRepository
	{
		Task<IEnumerable<spGetDashboardEstadoGeneral.Result>> spGetDashboardEstadoGeneral(spGetDashboardEstadoGeneral.Request model);
		Task<IEnumerable<spGetMetricasMercadoYMerma.Result>> spGetMetricasMercadoYMerma(spGetMetricasMercadoYMerma.Request model);
		Task<IEnumerable<spGetDesempenoVendedoresRutas.Result>> spGetDesempenoVendedoresRutas(spGetDesempenoVendedoresRutas.Request model);
		Task<IEnumerable<spGetResumenOperativoMedioDia.Result>> spGetResumenOperativoMedioDia(spGetResumenOperativoMedioDia.Request model);
		Task<IEnumerable<spGetAnalisisIACache.Result>> spGetAnalisisIACache(spGetAnalisisIACache.Request model);
		Task<spSaveAnalisisIACache.Result> spSaveAnalisisIACache(spSaveAnalisisIACache.Request model);
		Task<spSaveHandySyncCursor.Result> spSaveHandySyncCursor(spSaveHandySyncCursor.Request model);
	}
}
