/* ============================================================================
   Dashboard alineado a datos Handy/TAMIA reales:
   - Litros → Unidades vendidas (SUM PedidoDetalle.dcCantidad).
   - KPIs Estado General: quita Cobranza / Devolución / Merma / Fill Rate
     (paymentLog vacío, motivos tipados 0, ROUTESALE sin fill rate)
     y agrega Pedidos / Clientes con venta / Visitas.
   Aplicar en Engrama / esquema TAMIA después de 09–12.
============================================================================ */
SET NOCOUNT ON;
GO

/* --- Mercado: dcLitros pasa a significar unidades vendidas (misma columna Share) --- */
ALTER PROCEDURE TAMIA.spGetMetricasMercadoYMerma
(
    @iIdEmpresa     INT,
    @dtFechaInicio  DATE,
    @dtFechaFin     DATE,
    @iIdRuta        INT = 0,
    @iIdVendedor    INT = 0
)
AS
/*
** Nombre:       TAMIA.spGetMetricasMercadoYMerma
** Propósito:    Unidades y venta por sabor/presentación; venta por giro.
** Nota:         Columna dcLitros = unidades (SUM dcCantidad), no litros.
*/
BEGIN
    SET NOCOUNT ON;

    CREATE TABLE #Result
    (
        bResult             BIT DEFAULT (1),
        vchMessage          VARCHAR(500) DEFAULT (''),
        vchTipoRegistro     VARCHAR(20) DEFAULT (''),
        vchSabor            VARCHAR(80) DEFAULT (''),
        vchPresentacion     VARCHAR(80) DEFAULT (''),
        vchGiro             VARCHAR(80) DEFAULT (''),
        dcLitros            DECIMAL(18,4) DEFAULT (0), -- unidades vendidas (compat Share)
        mVenta              MONEY DEFAULT (0),
        mDevolucion         MONEY DEFAULT (0),
        mMerma              MONEY DEFAULT (0),
        dcPctMerma          DECIMAL(9,4) DEFAULT (0),
        dcPctDevolucion     DECIMAL(9,4) DEFAULT (0),
        vchTendencia        VARCHAR(20) DEFAULT ('Estable')
    );

    BEGIN TRY
        INSERT INTO #Result (vchTipoRegistro, vchSabor, vchPresentacion, dcLitros, mVenta, mDevolucion, mMerma, dcPctMerma, dcPctDevolucion)
        SELECT
            'SABOR',
            ISNULL(NULLIF(PA.vchSabor, ''), 'Sin sabor'),
            ISNULL(NULLIF(PA.vchPresentacion, ''), 'N/D'),
            -- Unidades físicas del detalle (no × litrosPorUnidad)
            SUM(CASE
                    WHEN P.vchTipoVenta IN ('PRESALE','ROUTESALE') AND PD.bDevolucion = 0
                    THEN PD.dcCantidad ELSE 0 END),
            SUM(CASE
                    WHEN P.vchTipoVenta IN ('PRESALE','ROUTESALE') AND PD.bDevolucion = 0
                    THEN PD.mTotal ELSE 0 END),
            SUM(CASE WHEN MD.vchTipo = 'return' OR (PD.bDevolucion = 1 AND ISNULL(MD.vchTipo, '') = '') THEN PD.mTotal ELSE 0 END),
            SUM(CASE WHEN MD.vchTipo = 'ullage' THEN PD.mTotal ELSE 0 END),
            0, 0
        FROM TAMIA.Pedido P WITH (NOLOCK)
        INNER JOIN TAMIA.PedidoDetalle PD WITH (NOLOCK) ON PD.iIdPedido = P.iIdPedido
        LEFT JOIN TAMIA.ProductoAtributo PA WITH (NOLOCK) ON PA.iIdProducto = PD.iIdProducto
        LEFT JOIN TAMIA.MotivoDevolucion MD WITH (NOLOCK) ON MD.iIdMotivoDevolucion = PD.iIdMotivoDevolucion
        WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
          AND P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
          AND (@iIdRuta = 0 OR P.iIdRuta = @iIdRuta)
          AND (@iIdVendedor = 0 OR P.iIdUsuario = @iIdVendedor)
        GROUP BY ISNULL(NULLIF(PA.vchSabor, ''), 'Sin sabor'), ISNULL(NULLIF(PA.vchPresentacion, ''), 'N/D');

        UPDATE #Result
        SET dcPctMerma = CASE WHEN mVenta = 0 THEN 0 ELSE (mMerma / NULLIF(mVenta, 0)) * 100 END,
            dcPctDevolucion = CASE WHEN mVenta = 0 THEN 0 ELSE (mDevolucion / NULLIF(mVenta, 0)) * 100 END,
            vchTendencia = CASE
                WHEN mMerma > mVenta * 0.05 THEN 'Bajando'
                WHEN mVenta > 0 AND mMerma < mVenta * 0.02 THEN 'Subiendo'
                ELSE 'Estable' END
        WHERE vchTipoRegistro = 'SABOR';

        INSERT INTO #Result (vchTipoRegistro, vchGiro, mVenta, dcLitros)
        SELECT
            'GIRO',
            ISNULL(NULLIF(CS.vchGiro, ''), ISNULL(CC.vchDescripcion, 'Sin giro')),
            SUM(CASE WHEN P.vchTipoVenta IN ('PRESALE','ROUTESALE') THEN P.mTotal ELSE 0 END),
            0
        FROM TAMIA.Pedido P WITH (NOLOCK)
        INNER JOIN TAMIA.Cliente C WITH (NOLOCK) ON C.iIdCliente = P.iIdCliente
        LEFT JOIN TAMIA.ClienteSegmento CS WITH (NOLOCK) ON CS.iIdCliente = C.iIdCliente
        LEFT JOIN TAMIA.CategoriaCliente CC WITH (NOLOCK) ON CC.iIdCategoriaCliente = C.iIdCategoriaCliente
        WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
          AND P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
          AND (@iIdRuta = 0 OR P.iIdRuta = @iIdRuta)
          AND (@iIdVendedor = 0 OR P.iIdUsuario = @iIdVendedor)
        GROUP BY ISNULL(NULLIF(CS.vchGiro, ''), ISNULL(CC.vchDescripcion, 'Sin giro'));

        IF NOT EXISTS (SELECT 1 FROM #Result)
            INSERT INTO #Result (bResult, vchMessage) VALUES (0, 'No se encontraron métricas de mercado/merma.');
    END TRY
    BEGIN CATCH
        INSERT INTO #Result (bResult, vchMessage)
        VALUES (0, CONCAT(ERROR_PROCEDURE(), ': ', ERROR_MESSAGE(), ' - Línea ', ERROR_LINE()));
    END CATCH;

    SELECT * FROM #Result;
    DROP TABLE #Result;
END
GO

/* --- Estado General: KPIs útiles con datos Handy actuales --- */
ALTER PROCEDURE TAMIA.spGetDashboardEstadoGeneral
(
    @iIdEmpresa     INT,
    @dtFechaInicio  DATE,
    @dtFechaFin     DATE,
    @iIdRuta        INT = 0,
    @iIdVendedor    INT = 0
)
AS
/*
** Nombre:       TAMIA.spGetDashboardEstadoGeneral
** Propósito:    KPIs, serie, rutas, alertas. Unidades = SUM(dcCantidad).
** Actualizado:  2026-12-10 — sin KPIs estructurales en 0 (cobranza/fill/merma tipada).
*/
BEGIN
    SET NOCOUNT ON;

    CREATE TABLE #Result
    (
        bResult             BIT DEFAULT (1),
        vchMessage          VARCHAR(500) DEFAULT (''),
        vchTipoRegistro     VARCHAR(20) DEFAULT (''),
        vchClave            VARCHAR(80) DEFAULT (''),
        vchEtiqueta         VARCHAR(120) DEFAULT (''),
        mValor              MONEY DEFAULT (0),
        mValorSecundario    MONEY DEFAULT (0),
        dcValor             DECIMAL(18,4) DEFAULT (0),
        dcVariacionPct      DECIMAL(9,4) DEFAULT (0),
        iEntero             INT DEFAULT (0),
        vchSubtitulo        VARCHAR(200) DEFAULT (''),
        vchSeveridad        VARCHAR(20) DEFAULT (''),
        vchCategoria        VARCHAR(40) DEFAULT (''),
        vchDescripcion      VARCHAR(500) DEFAULT (''),
        iIdAlerta           BIGINT DEFAULT (0),
        vchEstadoAlerta     VARCHAR(20) DEFAULT (''),
        dtUltimaSyncUtc     DATETIME2(0) DEFAULT ('1900-01-01'),
        bGranularidadHora   BIT DEFAULT (0)
    );

    BEGIN TRY
        DECLARE @bUnDia BIT = CASE WHEN @dtFechaInicio = @dtFechaFin THEN 1 ELSE 0 END;
        DECLARE @iDias INT = DATEDIFF(DAY, @dtFechaInicio, @dtFechaFin) + 1;
        DECLARE @dtPrevIni DATE = DATEADD(DAY, -@iDias, @dtFechaInicio);
        DECLARE @dtPrevFin DATE = DATEADD(DAY, -1, @dtFechaInicio);
        DECLARE @dtUltimaSync DATETIME2(0) =
        (
            SELECT ISNULL(MAX(dtUltimaSyncUtc), '1900-01-01')
            FROM TAMIA.SyncCursor WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa
        );

        DECLARE @mVentaBruta MONEY = 0, @mDevolucion MONEY = 0, @mMerma MONEY = 0, @mVentaNeta MONEY = 0;
        DECLARE @iPedidos INT = 0, @iPedidosEf INT = 0, @dcUnidades DECIMAL(18,4) = 0;
        DECLARE @iClientesVenta INT = 0;
        DECLARE @iVisitas INT = 0, @iVisitasEf INT = 0;
        DECLARE @mMeta MONEY = 0;

        SELECT
            @mVentaBruta = ISNULL(SUM(CASE WHEN P.vchTipoVenta IN ('PRESALE','ROUTESALE') THEN P.mTotal ELSE 0 END), 0),
            @iPedidos = ISNULL(SUM(CASE WHEN P.vchTipoVenta IN ('PRESALE','ROUTESALE') THEN 1 ELSE 0 END), 0),
            @iPedidosEf = ISNULL(SUM(CASE WHEN P.vchTipoVenta IN ('PRESALE','ROUTESALE') AND P.mTotal > 0 THEN 1 ELSE 0 END), 0),
            @iClientesVenta = ISNULL(COUNT(DISTINCT CASE
                WHEN P.vchTipoVenta IN ('PRESALE','ROUTESALE') AND P.mTotal > 0 THEN P.iIdCliente END), 0)
        FROM TAMIA.Pedido P WITH (NOLOCK)
        WHERE P.iIdEmpresa = @iIdEmpresa
          AND P.bDeleted = 0
          AND P.vchEstatusOperativo <> 'CANCELLED'
          AND P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
          AND (@iIdRuta = 0 OR P.iIdRuta = @iIdRuta)
          AND (@iIdVendedor = 0 OR P.iIdUsuario = @iIdVendedor);

        SELECT
            @mDevolucion = ISNULL(SUM(CASE WHEN MD.vchTipo = 'return' OR (PD.bDevolucion = 1 AND MD.iIdMotivoDevolucion = 0 AND P.vchTipoVenta = 'RETURNSALE') THEN PD.mTotal ELSE 0 END), 0),
            @mMerma = ISNULL(SUM(CASE WHEN MD.vchTipo = 'ullage' THEN PD.mTotal ELSE 0 END), 0),
            @dcUnidades = ISNULL(SUM(CASE
                WHEN P.vchTipoVenta IN ('PRESALE','ROUTESALE') AND PD.bDevolucion = 0
                THEN PD.dcCantidad ELSE 0 END), 0)
        FROM TAMIA.Pedido P WITH (NOLOCK)
        INNER JOIN TAMIA.PedidoDetalle PD WITH (NOLOCK) ON PD.iIdPedido = P.iIdPedido
        LEFT JOIN TAMIA.MotivoDevolucion MD WITH (NOLOCK) ON MD.iIdMotivoDevolucion = PD.iIdMotivoDevolucion
        WHERE P.iIdEmpresa = @iIdEmpresa
          AND P.bDeleted = 0
          AND P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
          AND (@iIdRuta = 0 OR P.iIdRuta = @iIdRuta)
          AND (@iIdVendedor = 0 OR P.iIdUsuario = @iIdVendedor);

        IF @mDevolucion = 0
        BEGIN
            SELECT @mDevolucion = ISNULL(SUM(P.mTotal), 0)
            FROM TAMIA.Pedido P WITH (NOLOCK)
            WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0 AND P.vchTipoVenta = 'RETURNSALE'
              AND P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
              AND (@iIdRuta = 0 OR P.iIdRuta = @iIdRuta)
              AND (@iIdVendedor = 0 OR P.iIdUsuario = @iIdVendedor);
        END

        SET @mVentaNeta = @mVentaBruta - @mDevolucion - @mMerma;

        SELECT
            @iVisitas = COUNT(1),
            @iVisitasEf = SUM(CASE WHEN RV.bEfectivo = 1 THEN 1 ELSE 0 END)
        FROM TAMIA.Visita V WITH (NOLOCK)
        LEFT JOIN TAMIA.ResultadoVisita RV WITH (NOLOCK) ON RV.iIdResultadoVisita = V.iIdResultadoVisita
        WHERE V.iIdEmpresa = @iIdEmpresa AND V.bDeleted = 0
          AND V.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
          AND (@iIdRuta = 0 OR V.iIdRuta = @iIdRuta)
          AND (@iIdVendedor = 0 OR V.iIdUsuario = @iIdVendedor);

        SELECT @mMeta = ISNULL(SUM(M.mMeta), 0)
        FROM TAMIA.MetaVenta M WITH (NOLOCK)
        WHERE M.iIdEmpresa = @iIdEmpresa AND M.bDeleted = 0
          AND M.dtInicio <= @dtFechaFin
          AND (@iIdVendedor = 0 OR M.iIdUsuario = @iIdVendedor);

        DECLARE @mVentaBrutaPrev MONEY = 0, @mDevPrev MONEY = 0, @mMermaPrev MONEY = 0, @mVentaNetaPrev MONEY = 0;
        SELECT @mVentaBrutaPrev = ISNULL(SUM(P.mTotal), 0)
        FROM TAMIA.Pedido P WITH (NOLOCK)
        WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
          AND P.vchTipoVenta IN ('PRESALE','ROUTESALE')
          AND P.dtFechaNegocio BETWEEN @dtPrevIni AND @dtPrevFin
          AND (@iIdRuta = 0 OR P.iIdRuta = @iIdRuta)
          AND (@iIdVendedor = 0 OR P.iIdUsuario = @iIdVendedor);

        SELECT
            @mDevPrev = ISNULL(SUM(CASE WHEN MD.vchTipo = 'return' OR P.vchTipoVenta = 'RETURNSALE' THEN PD.mTotal ELSE 0 END), 0),
            @mMermaPrev = ISNULL(SUM(CASE WHEN MD.vchTipo = 'ullage' THEN PD.mTotal ELSE 0 END), 0)
        FROM TAMIA.Pedido P WITH (NOLOCK)
        INNER JOIN TAMIA.PedidoDetalle PD WITH (NOLOCK) ON PD.iIdPedido = P.iIdPedido
        LEFT JOIN TAMIA.MotivoDevolucion MD WITH (NOLOCK) ON MD.iIdMotivoDevolucion = PD.iIdMotivoDevolucion
        WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
          AND P.dtFechaNegocio BETWEEN @dtPrevIni AND @dtPrevFin
          AND (@iIdRuta = 0 OR P.iIdRuta = @iIdRuta)
          AND (@iIdVendedor = 0 OR P.iIdUsuario = @iIdVendedor);

        SET @mVentaNetaPrev = @mVentaBrutaPrev - @mDevPrev - @mMermaPrev;

        DECLARE @dcVarVenta DECIMAL(9,4) =
            CASE WHEN @mVentaNetaPrev = 0 THEN 0
                 ELSE CAST(((@mVentaNeta - @mVentaNetaPrev) / NULLIF(@mVentaNetaPrev, 0)) * 100.0 AS DECIMAL(9,4))
            END;

        DECLARE @vchCmp VARCHAR(80) =
            CONCAT('vs. ', CONVERT(VARCHAR(5), @dtPrevIni, 103), '-', CONVERT(VARCHAR(5), @dtPrevFin, 103));

        /* KPIs con dato real Handy: sin Cobranza / FillRate / Merma tipada / Dev como tarjeta */
        INSERT INTO #Result (vchTipoRegistro, vchClave, vchEtiqueta, mValor, mValorSecundario, dcValor, dcVariacionPct, iEntero, vchSubtitulo, dtUltimaSyncUtc, bGranularidadHora)
        VALUES
        ('KPI', 'VENTA_NETA', 'Venta neta', @mVentaNeta, @mVentaBruta, 0, @dcVarVenta, @iPedidos,
            CONCAT('Bruta $', CONVERT(VARCHAR(30), CAST(@mVentaBruta AS MONEY)), ' · ', @iPedidos, ' pedidos · ', @vchCmp), @dtUltimaSync, @bUnDia),
        ('KPI', 'UNIDADES', 'Unidades vendidas', 0, 0, @dcUnidades, 0, CAST(@dcUnidades AS INT),
            'SUM(cantidad) en detalle de venta', @dtUltimaSync, @bUnDia),
        ('KPI', 'PEDIDOS', 'Pedidos', 0, 0, 0, 0, @iPedidos,
            CONCAT(@iPedidosEf, ' con monto > 0'), @dtUltimaSync, @bUnDia),
        ('KPI', 'CLIENTES', 'Clientes con venta', 0, 0, 0, 0, @iClientesVenta,
            'distintos con pedido > 0', @dtUltimaSync, @bUnDia),
        ('KPI', 'VISITAS', 'Visitas', 0, 0, 0, 0, @iVisitas,
            CONCAT(@iVisitasEf, ' efectivas'), @dtUltimaSync, @bUnDia),
        ('KPI', 'EFECTIVIDAD', 'Efectividad visitas', 0, 0,
            CASE WHEN @iVisitas = 0 THEN 0 ELSE (CAST(@iVisitasEf AS DECIMAL(18,4)) / NULLIF(@iVisitas, 0)) * 100 END,
            0, @iVisitas, CONCAT(@iVisitasEf, ' de ', @iVisitas, ' con venta'), @dtUltimaSync, @bUnDia),
        ('KPI', 'TICKET', 'Ticket promedio', CASE WHEN @iPedidosEf = 0 THEN 0 ELSE @mVentaNeta / @iPedidosEf END, 0, 0, 0, @iPedidosEf,
            'venta neta / pedidos efectivos', @dtUltimaSync, @bUnDia),
        ('KPI', 'META', 'Avance vs. meta', @mMeta, @mVentaNeta,
            CASE WHEN @mMeta = 0 THEN 0 ELSE (@mVentaNeta / NULLIF(@mMeta, 0)) * 100 END,
            0, 0, 'sin MetaVenta = 0%', @dtUltimaSync, @bUnDia);

        IF @bUnDia = 1
        BEGIN
            INSERT INTO #Result (vchTipoRegistro, vchClave, vchEtiqueta, mValor, mValorSecundario, dcValor, iEntero, bGranularidadHora, dtUltimaSyncUtc)
            SELECT
                'SERIE', 'HORA', RIGHT('0' + CAST(H.iHora AS VARCHAR(2)), 2) + ':00',
                ISNULL(SUM(CASE WHEN P.vchTipoVenta IN ('PRESALE','ROUTESALE') THEN P.mTotal ELSE 0 END), 0),
                0, 0, H.iHora, 1, @dtUltimaSync
            FROM (SELECT TOP (24) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 AS iHora FROM sys.all_objects) H
            LEFT JOIN TAMIA.Pedido P WITH (NOLOCK)
                ON P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
               AND P.dtFechaNegocio = @dtFechaInicio AND P.iHoraNegocio = H.iHora
               AND (@iIdRuta = 0 OR P.iIdRuta = @iIdRuta)
               AND (@iIdVendedor = 0 OR P.iIdUsuario = @iIdVendedor)
            WHERE H.iHora BETWEEN 7 AND 19
            GROUP BY H.iHora
            ORDER BY H.iHora;

            UPDATE S
            SET mValorSecundario = ISNULL(D.mDev, 0),
                dcValor = ISNULL(D.mMerma, 0)
            FROM #Result S
            OUTER APPLY
            (
                SELECT
                    SUM(CASE WHEN MD.vchTipo = 'return' OR P.vchTipoVenta = 'RETURNSALE' THEN PD.mTotal ELSE 0 END) AS mDev,
                    SUM(CASE WHEN MD.vchTipo = 'ullage' THEN PD.mTotal ELSE 0 END) AS mMerma
                FROM TAMIA.Pedido P WITH (NOLOCK)
                INNER JOIN TAMIA.PedidoDetalle PD WITH (NOLOCK) ON PD.iIdPedido = P.iIdPedido
                LEFT JOIN TAMIA.MotivoDevolucion MD WITH (NOLOCK) ON MD.iIdMotivoDevolucion = PD.iIdMotivoDevolucion
                WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
                  AND P.dtFechaNegocio = @dtFechaInicio AND P.iHoraNegocio = S.iEntero
                  AND (@iIdRuta = 0 OR P.iIdRuta = @iIdRuta)
                  AND (@iIdVendedor = 0 OR P.iIdUsuario = @iIdVendedor)
            ) D
            WHERE S.vchTipoRegistro = 'SERIE';
        END
        ELSE
        BEGIN
            -- iEntero = días desde 1900-01-01 para orden cronológico estable en el cliente
            INSERT INTO #Result (vchTipoRegistro, vchClave, vchEtiqueta, mValor, mValorSecundario, dcValor, iEntero, bGranularidadHora, dtUltimaSyncUtc)
            SELECT
                'SERIE', 'DIA',
                CONVERT(VARCHAR(5), D.dtFecha, 103),
                ISNULL(SUM(CASE WHEN P.vchTipoVenta IN ('PRESALE','ROUTESALE') THEN P.mTotal ELSE 0 END), 0),
                0, 0, DATEDIFF(DAY, '19000101', D.dtFecha), 0, @dtUltimaSync
            FROM
            (
                SELECT DATEADD(DAY, n.iNum, @dtFechaInicio) AS dtFecha
                FROM (SELECT TOP (366) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 AS iNum FROM sys.all_objects) n
                WHERE DATEADD(DAY, n.iNum, @dtFechaInicio) <= @dtFechaFin
            ) D
            LEFT JOIN TAMIA.Pedido P WITH (NOLOCK)
                ON P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0 AND P.dtFechaNegocio = D.dtFecha
               AND (@iIdRuta = 0 OR P.iIdRuta = @iIdRuta)
               AND (@iIdVendedor = 0 OR P.iIdUsuario = @iIdVendedor)
            GROUP BY D.dtFecha
            ORDER BY D.dtFecha;

            UPDATE S
            SET mValorSecundario = ISNULL(D.mDev, 0),
                dcValor = ISNULL(D.mMerma, 0)
            FROM #Result S
            OUTER APPLY
            (
                SELECT
                    SUM(CASE WHEN MD.vchTipo = 'return' OR P.vchTipoVenta = 'RETURNSALE' THEN PD.mTotal ELSE 0 END) AS mDev,
                    SUM(CASE WHEN MD.vchTipo = 'ullage' THEN PD.mTotal ELSE 0 END) AS mMerma
                FROM TAMIA.Pedido P WITH (NOLOCK)
                INNER JOIN TAMIA.PedidoDetalle PD WITH (NOLOCK) ON PD.iIdPedido = P.iIdPedido
                LEFT JOIN TAMIA.MotivoDevolucion MD WITH (NOLOCK) ON MD.iIdMotivoDevolucion = PD.iIdMotivoDevolucion
                WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
                  AND CONVERT(VARCHAR(5), P.dtFechaNegocio, 103) = S.vchEtiqueta
                  AND (@iIdRuta = 0 OR P.iIdRuta = @iIdRuta)
                  AND (@iIdVendedor = 0 OR P.iIdUsuario = @iIdVendedor)
            ) D
            WHERE S.vchTipoRegistro = 'SERIE' AND S.vchClave = 'DIA';
        END

        INSERT INTO #Result (vchTipoRegistro, vchClave, vchEtiqueta, mValor, mValorSecundario, vchSubtitulo, dtUltimaSyncUtc, bGranularidadHora)
        SELECT
            'RUTA', 'RUTA',
            CASE WHEN ISNULL(P.iIdRuta, 0) = 0 THEN ISNULL(NULLIF(U.vchNombre, ''), 'Sin ruta')
                 ELSE ISNULL(NULLIF(U.vchNombre, ''), CONCAT('Ruta ', P.iIdRuta)) END,
            SUM(CASE WHEN P.vchTipoVenta IN ('PRESALE','ROUTESALE') THEN P.mTotal ELSE 0 END),
            ISNULL((
                SELECT SUM(PD.mTotal)
                FROM TAMIA.Pedido P2 WITH (NOLOCK)
                INNER JOIN TAMIA.PedidoDetalle PD WITH (NOLOCK) ON PD.iIdPedido = P2.iIdPedido
                LEFT JOIN TAMIA.MotivoDevolucion MD WITH (NOLOCK) ON MD.iIdMotivoDevolucion = PD.iIdMotivoDevolucion
                WHERE P2.iIdEmpresa = @iIdEmpresa AND P2.bDeleted = 0 AND P2.iIdUsuario = P.iIdUsuario
                  AND P2.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
                  AND MD.vchTipo = 'ullage'
            ), 0),
            ISNULL(U.vchNombre, ''),
            @dtUltimaSync, @bUnDia
        FROM TAMIA.Pedido P WITH (NOLOCK)
        LEFT JOIN TAMIA.Usuario U WITH (NOLOCK) ON U.iIdUsuario = P.iIdUsuario
        WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
          AND P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
          AND (@iIdRuta = 0 OR P.iIdRuta = @iIdRuta)
          AND (@iIdVendedor = 0 OR P.iIdUsuario = @iIdVendedor)
        GROUP BY P.iIdUsuario, P.iIdRuta, U.vchNombre;

        INSERT INTO #Result (vchTipoRegistro, vchClave, vchEtiqueta, vchSeveridad, vchCategoria, vchDescripcion, iIdAlerta, vchEstadoAlerta, dtUltimaSyncUtc, bGranularidadHora)
        SELECT
            'ALERTA', 'ALERTA', A.vchCategoria, A.vchSeveridad, A.vchCategoria, A.vchDescripcion,
            A.iIdAlerta, A.vchEstado, @dtUltimaSync, @bUnDia
        FROM TAMIA.Alerta A WITH (NOLOCK)
        WHERE A.iIdEmpresa = @iIdEmpresa
          AND A.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
          AND A.vchEstado = 'Abierta';

        IF NOT EXISTS (SELECT 1 FROM #Result)
            INSERT INTO #Result (bResult, vchMessage) VALUES (0, 'No se encontraron registros para el periodo.');
    END TRY
    BEGIN CATCH
        INSERT INTO #Result (bResult, vchMessage)
        VALUES (0, CONCAT(ERROR_PROCEDURE(), ': ', ERROR_MESSAGE(), ' - Línea ', ERROR_LINE()));
    END CATCH;

    SELECT * FROM #Result;
    DROP TABLE #Result;
END
GO
