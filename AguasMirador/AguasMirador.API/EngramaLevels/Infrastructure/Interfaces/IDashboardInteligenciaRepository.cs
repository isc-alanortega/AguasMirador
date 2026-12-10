using AguasMirador.API.EngramaLevels.Infrastructure.Entity;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Interfaces
{
	/// <summary>
	/// Contrato de acceso a SPs del esquema TAMIA para Dashboard / IA / Sync.
	/// </summary>
	public interface IDashboardInteligenciaRepository
	{
		Task<IEnumerable<spGetDashboardEstadoGeneral.Result>> spGetDashboardEstadoGeneral(spGetDashboardEstadoGeneral.Request model);
		Task<IEnumerable<spGetMetricasMercadoYMerma.Result>> spGetMetricasMercadoYMerma(spGetMetricasMercadoYMerma.Request model);
		Task<IEnumerable<spGetDesempenoVendedoresRutas.Result>> spGetDesempenoVendedoresRutas(spGetDesempenoVendedoresRutas.Request model);
		Task<IEnumerable<spGetClientesCrecimiento.Result>> spGetClientesCrecimiento(spGetClientesCrecimiento.Request model);
		Task<IEnumerable<spGetProductoDetalle.Result>> spGetProductoDetalle(spGetProductoDetalle.Request model);
		Task<IEnumerable<spGetRutaDetalle.Result>> spGetRutaDetalle(spGetRutaDetalle.Request model);
		Task<IEnumerable<spGetPedidoTicket.Result>> spGetPedidoTicket(spGetPedidoTicket.Request model);
		Task<IEnumerable<spGetClienteDetalle.Result>> spGetClienteDetalle(spGetClienteDetalle.Request model);
		Task<IEnumerable<spGetMotivoSinVentaDetalle.Result>> spGetMotivoSinVentaDetalle(spGetMotivoSinVentaDetalle.Request model);
		Task<IEnumerable<spGetClientesPareto.Result>> spGetClientesPareto(spGetClientesPareto.Request model);
		Task<IEnumerable<spGetResumenOperativoMedioDia.Result>> spGetResumenOperativoMedioDia(spGetResumenOperativoMedioDia.Request model);
		Task<IEnumerable<spGetAnalisisIACache.Result>> spGetAnalisisIACache(spGetAnalisisIACache.Request model);
		Task<spSaveAnalisisIACache.Result> spSaveAnalisisIACache(spSaveAnalisisIACache.Request model);
		Task<spSaveHandySyncCursor.Result> spSaveHandySyncCursor(spSaveHandySyncCursor.Request model);
	}
}
