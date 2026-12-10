/* ============================================================================
   TAMIA — Limpia final del espejo Handy (post probe run 1 + resync)
   Criterio: 0 filas + sin referencia en dashboard + probe vacío/404.
   Ejecutado 2026-12-10 tras validar matriz.
============================================================================ */
SET NOCOUNT ON;
GO

/* ---------- DROP tablas espejo sin uso en tenant El Mirador ---------- */
IF OBJECT_ID(N'TAMIA.spSavePromocionHandy') IS NOT NULL DROP PROCEDURE TAMIA.spSavePromocionHandy;
IF OBJECT_ID(N'TAMIA.PromocionHandy') IS NOT NULL DROP TABLE TAMIA.PromocionHandy;

IF OBJECT_ID(N'TAMIA.spSaveNotaCreditoHandy') IS NOT NULL DROP PROCEDURE TAMIA.spSaveNotaCreditoHandy;
IF OBJECT_ID(N'TAMIA.NotaCreditoHandy') IS NOT NULL DROP TABLE TAMIA.NotaCreditoHandy;

IF OBJECT_ID(N'TAMIA.spSaveMovimientoInventarioHandy') IS NOT NULL DROP PROCEDURE TAMIA.spSaveMovimientoInventarioHandy;
IF OBJECT_ID(N'TAMIA.MovimientoInventarioHandy') IS NOT NULL DROP TABLE TAMIA.MovimientoInventarioHandy;

IF OBJECT_ID(N'TAMIA.spSavePedidoConciliacion') IS NOT NULL DROP PROCEDURE TAMIA.spSavePedidoConciliacion;
IF OBJECT_ID(N'TAMIA.PedidoConciliacion') IS NOT NULL DROP TABLE TAMIA.PedidoConciliacion;

IF OBJECT_ID(N'TAMIA.spSaveVisitaProgramadaHandy') IS NOT NULL DROP PROCEDURE TAMIA.spSaveVisitaProgramadaHandy;
IF OBJECT_ID(N'TAMIA.VisitaProgramadaHandy') IS NOT NULL DROP TABLE TAMIA.VisitaProgramadaHandy;

IF OBJECT_ID(N'TAMIA.spSavePrecioClienteProducto') IS NOT NULL DROP PROCEDURE TAMIA.spSavePrecioClienteProducto;
IF OBJECT_ID(N'TAMIA.PrecioClienteProducto') IS NOT NULL DROP TABLE TAMIA.PrecioClienteProducto;
GO

PRINT 'Limpia aplicada. Se conservan: ListaPrecio, InventarioHandy, ImpuestoHandy, SatCatalogoHandy (muestra), MetaVenta, EntregaHandy, UsuarioDistanciaDiaria, columnas Producto/Cliente.';
GO

/* Auditoría post-limpia */
SELECT 'ListaPrecio' AS vchTabla, COUNT(*) AS iFilas FROM TAMIA.ListaPrecio
UNION ALL SELECT 'InventarioHandy', COUNT(*) FROM TAMIA.InventarioHandy
UNION ALL SELECT 'ImpuestoHandy', COUNT(*) FROM TAMIA.ImpuestoHandy
UNION ALL SELECT 'SatCatalogoHandy', COUNT(*) FROM TAMIA.SatCatalogoHandy
UNION ALL SELECT 'MetaVenta', COUNT(*) FROM TAMIA.MetaVenta
UNION ALL SELECT 'EntregaHandy', COUNT(*) FROM TAMIA.EntregaHandy
UNION ALL SELECT 'UsuarioDistanciaDiaria', COUNT(*) FROM TAMIA.UsuarioDistanciaDiaria
ORDER BY 1;
GO
