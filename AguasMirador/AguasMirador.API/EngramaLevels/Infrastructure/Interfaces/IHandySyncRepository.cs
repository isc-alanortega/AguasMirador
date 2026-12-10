using AguasMirador.API.EngramaLevels.Infrastructure.Entity;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Interfaces
{
	/// <summary>
	/// Contrato de acceso a los SPs TAMIA de la sincronización Handy (config, upserts espejo y control de ejecución).
	/// </summary>
	public interface IHandySyncRepository
	{
		/// <summary>Upsert de un parámetro de configuración (CfgParametro).</summary>
		Task<spSaveCfgParametro.Result> spSaveCfgParametro(spSaveCfgParametro.Request model);

		/// <summary>Lee el valor de un parámetro de configuración.</summary>
		Task<spGetCfgParametro.Result> spGetCfgParametro(spGetCfgParametro.Request model);

		/// <summary>Estado de configuración, última ejecución y conteos del espejo Handy.</summary>
		Task<spGetHandySyncEstado.Result> spGetHandySyncEstado(spGetHandySyncEstado.Request model);

		/// <summary>Upsert de Usuario espejo Handy.</summary>
		Task<spSaveUsuario.Result> spSaveUsuario(spSaveUsuario.Request model);

		/// <summary>Upsert de Producto espejo Handy.</summary>
		Task<spSaveProducto.Result> spSaveProducto(spSaveProducto.Request model);

		/// <summary>Upsert de Cliente espejo Handy.</summary>
		Task<spSaveCliente.Result> spSaveCliente(spSaveCliente.Request model);

		/// <summary>Upsert de Ruta espejo Handy.</summary>
		Task<spSaveRuta.Result> spSaveRuta(spSaveRuta.Request model);

		/// <summary>Upsert de Pedido + detalle (TVP DTPedidoDetalle).</summary>
		Task<spSavePedido.Result> spSavePedido(spSavePedido.Request model);

		/// <summary>Upsert de Cobranza espejo Handy.</summary>
		Task<spSaveCobranza.Result> spSaveCobranza(spSaveCobranza.Request model);

		/// <summary>Upsert de Visita espejo Handy.</summary>
		Task<spSaveVisita.Result> spSaveVisita(spSaveVisita.Request model);

		/// <summary>Upsert de motivo de devolución/merma espejo Handy.</summary>
		Task<spSaveMotivoDevolucion.Result> spSaveMotivoDevolucion(spSaveMotivoDevolucion.Request model);

		/// <summary>Upsert de resultado de visita espejo Handy.</summary>
		Task<spSaveResultadoVisita.Result> spSaveResultadoVisita(spSaveResultadoVisita.Request model);

		/// <summary>Upsert de Zona espejo Handy.</summary>
		Task<spSaveZona.Result> spSaveZona(spSaveZona.Request model);

		/// <summary>Upsert de categoría de cliente espejo Handy.</summary>
		Task<spSaveCategoriaCliente.Result> spSaveCategoriaCliente(spSaveCategoriaCliente.Request model);

		/// <summary>Upsert de familia de producto espejo Handy.</summary>
		Task<spSaveFamiliaProducto.Result> spSaveFamiliaProducto(spSaveFamiliaProducto.Request model);

		/// <summary>Upsert de categoría de producto espejo Handy.</summary>
		Task<spSaveCategoriaProducto.Result> spSaveCategoriaProducto(spSaveCategoriaProducto.Request model);

		/// <summary>Upsert de atributos locales del producto (sabor, presentación, litros).</summary>
		Task<spSaveProductoAtributo.Result> spSaveProductoAtributo(spSaveProductoAtributo.Request model);

		/// <summary>Abre una ejecución de sync por recurso.</summary>
		Task<spSaveSyncEjecucionStart.Result> spSaveSyncEjecucionStart(spSaveSyncEjecucionStart.Request model);

		/// <summary>Cierra una ejecución de sync (totales y resultado).</summary>
		Task<spSaveSyncEjecucionEnd.Result> spSaveSyncEjecucionEnd(spSaveSyncEjecucionEnd.Request model);

		/// <summary>Inicia un run de probe Handy.</summary>
		Task<spSaveHandyProbeRunStart.Result> spSaveHandyProbeRunStart(spSaveHandyProbeRunStart.Request model);

		/// <summary>Cierra un run de probe Handy.</summary>
		Task<spSaveHandyProbeRunEnd.Result> spSaveHandyProbeRunEnd(spSaveHandyProbeRunEnd.Request model);

		/// <summary>Guarda el resultado de un endpoint probeado.</summary>
		Task<spSaveHandyProbeResult.Result> spSaveHandyProbeResult(spSaveHandyProbeResult.Request model);

		/// <summary>Lee el último run de probe + filas RESULT.</summary>
		Task<IEnumerable<spGetHandyProbeLastRun.Result>> spGetHandyProbeLastRun(spGetHandyProbeLastRun.Request model);

		Task<spSaveListaPrecio.Result> spSaveListaPrecio(spSaveListaPrecio.Request model);
		Task<spSavePrecioClienteProducto.Result> spSavePrecioClienteProducto(spSavePrecioClienteProducto.Request model);
		Task<spSaveMetaVenta.Result> spSaveMetaVenta(spSaveMetaVenta.Request model);
		Task<spSaveUsuarioDistanciaDiaria.Result> spSaveUsuarioDistanciaDiaria(spSaveUsuarioDistanciaDiaria.Request model);
		Task<spSaveInventarioHandy.Result> spSaveInventarioHandy(spSaveInventarioHandy.Request model);
		Task<spClearInventarioHandy.Result> spClearInventarioHandy(spClearInventarioHandy.Request model);
		Task<spSaveImpuestoHandy.Result> spSaveImpuestoHandy(spSaveImpuestoHandy.Request model);
		Task<spSaveSatCatalogoHandy.Result> spSaveSatCatalogoHandy(spSaveSatCatalogoHandy.Request model);
		Task<spSavePedidoConciliacion.Result> spSavePedidoConciliacion(spSavePedidoConciliacion.Request model);
		Task<spSaveNotaCreditoHandy.Result> spSaveNotaCreditoHandy(spSaveNotaCreditoHandy.Request model);
		Task<spSavePromocionHandy.Result> spSavePromocionHandy(spSavePromocionHandy.Request model);
		Task<spSaveEntregaHandy.Result> spSaveEntregaHandy(spSaveEntregaHandy.Request model);
		Task<spSaveVisitaProgramadaHandy.Result> spSaveVisitaProgramadaHandy(spSaveVisitaProgramadaHandy.Request model);
		Task<spSaveMovimientoInventarioHandy.Result> spSaveMovimientoInventarioHandy(spSaveMovimientoInventarioHandy.Request model);
	}
}
