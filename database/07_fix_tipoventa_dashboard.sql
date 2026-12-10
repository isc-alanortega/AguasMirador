/*
================================================================================
  Fix: normaliza vchTipoVenta Handy (español) → códigos Engrama del dashboard.
  Sin esto spGetDashboard* deja VENTA_NETA / series / rutas en 0.
================================================================================
*/
SET NOCOUNT ON;
GO

UPDATE TAMIA.Pedido
SET vchTipoVenta = N'ROUTESALE'
WHERE vchTipoVenta IN (N'Venta en ruta', N'Venta en Ruta', N'Route sale', N'routeSale', N'ROUTESALE');
GO

UPDATE TAMIA.Pedido
SET vchTipoVenta = N'PRESALE'
WHERE vchTipoVenta IN (N'Preventa', N'Pre-sale', N'Pre sale', N'presale', N'PRESALE');
GO

UPDATE TAMIA.Pedido
SET vchTipoVenta = N'RETURNSALE'
WHERE vchTipoVenta IN (N'Devolución', N'Devolucion', N'Return', N'returnSale', N'RETURNSALE');
GO

-- Estatus cancelado en español no debe entrar a KPIs (el SP filtra CANCELLED)
UPDATE TAMIA.Pedido
SET vchEstatusOperativo = N'CANCELLED'
WHERE vchEstatusOperativo IN (N'Cancelado', N'Cancelada', N'CANCELLED', N'Canceled');
GO

SELECT vchTipoVenta, COUNT(*) cnt, SUM(mTotal) total
FROM TAMIA.Pedido WHERE bDeleted = 0
GROUP BY vchTipoVenta
ORDER BY cnt DESC;
GO
