/* ============================================================================
   Ajustes dashboard:
   - Variación venta = neta actual vs neta del periodo anterior (misma duración).
   - Serie diaria con etiqueta corta dd/MM y merma/dev enriquecidas.
   - Desempeño: si iIdRuta=0 usa nombre del vendedor (no "Ruta 0").
   Ejecutar en Engrama / esquema TAMIA.
============================================================================ */
SET NOCOUNT ON;
GO

/* --- Estado General: variación y serie --- */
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
** Propósito:    KPIs, serie, rutas, alertas. Variación neta vs neta periodo previo.
** Actualizado:  2026-12-10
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
        DECLARE @iPedidos INT = 0, @iPedidosEf INT = 0, @dcLitros DECIMAL(18,4) = 0;
        DECLARE @mCobranza MONEY = 0, @mCobEf MONEY = 0, @mCobTr MONEY = 0;
        DECLARE @iVisitas INT = 0, @iVisitasEf INT = 0;
        DECLARE @mVentaEntregada MONEY = 0, @mMeta MONEY = 0;

        SELECT
            @mVentaBruta = ISNULL(SUM(CASE WHEN P.vchTipoVenta IN ('PRESALE','ROUTESALE') THEN P.mTotal ELSE 0 END), 0),
            @iPedidos = ISNULL(SUM(CASE WHEN P.vchTipoVenta IN ('PRESALE','ROUTESALE') THEN 1 ELSE 0 END), 0),
            @iPedidosEf = ISNULL(SUM(CASE WHEN P.vchTipoVenta IN ('PRESALE','ROUTESALE') AND P.mTotal > 0 THEN 1 ELSE 0 END), 0)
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
            @dcLitros = ISNULL(SUM(CASE WHEN P.vchTipoVenta IN ('PRESALE','ROUTESALE') AND PD.bDevolucion = 0 THEN PD.dcCantidad * ISNULL(PA.dcLitrosPorUnidad, 0) ELSE 0 END), 0),
            @mVentaEntregada = ISNULL(SUM(CASE WHEN P.vchTipoVenta = 'PRESALE' THEN PD.dcCantidadEntregada * PD.mPrecio ELSE 0 END), 0)
        FROM TAMIA.Pedido P WITH (NOLOCK)
        INNER JOIN TAMIA.PedidoDetalle PD WITH (NOLOCK) ON PD.iIdPedido = P.iIdPedido
        LEFT JOIN TAMIA.MotivoDevolucion MD WITH (NOLOCK) ON MD.iIdMotivoDevolucion = PD.iIdMotivoDevolucion
        LEFT JOIN TAMIA.ProductoAtributo PA WITH (NOLOCK) ON PA.iIdProducto = PD.iIdProducto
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
            @mCobranza = ISNULL(SUM(C.mMonto), 0),
            @mCobEf = ISNULL(SUM(CASE WHEN C.vchTipoPago = 'cash' THEN C.mMonto ELSE 0 END), 0),
            @mCobTr = ISNULL(SUM(CASE WHEN C.vchTipoPago IN ('wire_transfer','debit_card','credit_card','check') THEN C.mMonto ELSE 0 END), 0)
        FROM TAMIA.Cobranza C WITH (NOLOCK)
        WHERE C.iIdEmpresa = @iIdEmpresa AND C.bEnabled = 1 AND C.bDeleted = 0
          AND C.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
          AND (@iIdVendedor = 0 OR C.iIdUsuario = @iIdVendedor);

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

        /* Periodo anterior: misma duración, venta neta (bruta − return/ullage simplificado) */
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

        INSERT INTO #Result (vchTipoRegistro, vchClave, vchEtiqueta, mValor, mValorSecundario, dcValor, dcVariacionPct, iEntero, vchSubtitulo, dtUltimaSyncUtc, bGranularidadHora)
        VALUES
        ('KPI', 'VENTA_NETA', 'Venta neta', @mVentaNeta, @mVentaBruta, 0, @dcVarVenta, @iPedidos,
            CONCAT('Bruta $', CONVERT(VARCHAR(30), CAST(@mVentaBruta AS MONEY)), ' · ', @iPedidos, ' pedidos · ', @vchCmp), @dtUltimaSync, @bUnDia),
        ('KPI', 'LITROS', 'Litros vendidos', 0, 0, @dcLitros, 0, 0, 'volumen operativo', @dtUltimaSync, @bUnDia),
        ('KPI', 'COBRANZA', 'Cobranza', @mCobranza, @mCobEf, CASE WHEN @mVentaNeta = 0 THEN 0 ELSE (@mCobranza / NULLIF(@mVentaNeta, 0)) * 100 END, 0, 0,
            CONCAT('Efectivo $', CONVERT(VARCHAR(30), @mCobEf), ' · Transf $', CONVERT(VARCHAR(30), @mCobTr)), @dtUltimaSync, @bUnDia),
        ('KPI', 'DEVOLUCION', 'Devolución', @mDevolucion, 0, CASE WHEN @mVentaBruta = 0 THEN 0 ELSE (@mDevolucion / NULLIF(@mVentaBruta, 0)) * 100 END, 0, 0, 'motivo return', @dtUltimaSync, @bUnDia),
        ('KPI', 'MERMA', 'Merma', @mMerma, 0, CASE WHEN @mVentaBruta = 0 THEN 0 ELSE (@mMerma / NULLIF(@mVentaBruta, 0)) * 100 END, 0, 0, 'motivo ullage', @dtUltimaSync, @bUnDia),
        ('KPI', 'EFECTIVIDAD', 'Efectividad visitas', 0, 0, CASE WHEN @iVisitas = 0 THEN 0 ELSE (CAST(@iVisitasEf AS DECIMAL(18,4)) / NULLIF(@iVisitas, 0)) * 100 END, 0, @iVisitas,
            CONCAT(@iVisitasEf, ' de ', @iVisitas, ' con venta'), @dtUltimaSync, @bUnDia),
        ('KPI', 'TICKET', 'Ticket promedio', CASE WHEN @iPedidosEf = 0 THEN 0 ELSE @mVentaNeta / @iPedidosEf END, 0, 0, 0, @iPedidosEf, 'venta neta / pedidos efectivos', @dtUltimaSync, @bUnDia),
        ('KPI', 'FILL_RATE', 'Nivel de servicio', 0, 0, CASE WHEN @mVentaBruta = 0 THEN 0 ELSE (@mVentaEntregada / NULLIF(@mVentaBruta, 0)) * 100 END, 0, 0, 'entregado / levantado (preventa)', @dtUltimaSync, @bUnDia),
        ('KPI', 'META', 'Avance vs. meta', @mMeta, @mVentaNeta, CASE WHEN @mMeta = 0 THEN 0 ELSE (@mVentaNeta / NULLIF(@mMeta, 0)) * 100 END, 0, 0, 'sin MetaVenta = 0%', @dtUltimaSync, @bUnDia);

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
            GROUP BY H.iHora;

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
            INSERT INTO #Result (vchTipoRegistro, vchClave, vchEtiqueta, mValor, mValorSecundario, dcValor, iEntero, bGranularidadHora, dtUltimaSyncUtc)
            SELECT
                'SERIE', 'DIA',
                CONVERT(VARCHAR(5), D.dtFecha, 103), -- dd/MM (eje X legible)
                ISNULL(SUM(CASE WHEN P.vchTipoVenta IN ('PRESALE','ROUTESALE') THEN P.mTotal ELSE 0 END), 0),
                0, 0, 0, 0, @dtUltimaSync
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
            GROUP BY D.dtFecha;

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

/* --- Desempeño: etiqueta de ruta --- */
ALTER PROCEDURE TAMIA.spGetDesempenoVendedoresRutas
(
    @iIdEmpresa     INT,
    @dtFechaInicio  DATE,
    @dtFechaFin     DATE,
    @iIdRuta        INT = 0,
    @iIdVendedor    INT = 0
)
AS
BEGIN
    SET NOCOUNT ON;

    CREATE TABLE #Result
    (
        bResult                 BIT DEFAULT (1),
        vchMessage              VARCHAR(500) DEFAULT (''),
        vchTipoRegistro         VARCHAR(20) DEFAULT (''),
        iIdVendedor             INT DEFAULT (0),
        vchVendedor             VARCHAR(150) DEFAULT (''),
        iIdRuta                 INT DEFAULT (0),
        vchRuta                 VARCHAR(80) DEFAULT (''),
        iClientesVisitados      INT DEFAULT (0),
        iClientesAsignados      INT DEFAULT (0),
        iPedidos                INT DEFAULT (0),
        mVenta                  MONEY DEFAULT (0),
        mMeta                   MONEY DEFAULT (0),
        dcPctAvanceMeta         DECIMAL(9,4) DEFAULT (0),
        dcEfectividadPct        DECIMAL(9,4) DEFAULT (0),
        mTicketPromedio         MONEY DEFAULT (0),
        mMerma                  MONEY DEFAULT (0),
        dcPctMerma              DECIMAL(9,4) DEFAULT (0),
        mDevolucion             MONEY DEFAULT (0),
        mCobranza               MONEY DEFAULT (0),
        iMinutosVisitaPromedio  INT DEFAULT (0),
        dcPctGeocercaOk         DECIMAL(9,4) DEFAULT (0),
        dcKmRecorridos          DECIMAL(18,4) DEFAULT (0),
        vchSemaforo             VARCHAR(40) DEFAULT ('En ritmo'),
        vchMotivoSinVenta       VARCHAR(120) DEFAULT (''),
        iCantidadMotivo         INT DEFAULT (0)
    );

    BEGIN TRY
        ;WITH Vis AS
        (
            SELECT
                V.iIdUsuario,
                COUNT(1) AS iVisitas,
                SUM(CASE WHEN RV.bEfectivo = 1 THEN 1 ELSE 0 END) AS iVisitasEf,
                COUNT(DISTINCT V.iIdCliente) AS iClientesVisitados,
                AVG(CAST(V.iMinutosDuracion AS DECIMAL(18,4))) AS dcMinProm,
                AVG(CASE WHEN V.bDentroGeocerca = 1 THEN 1.0 ELSE 0.0 END) * 100.0 AS dcGeo
            FROM TAMIA.Visita V WITH (NOLOCK)
            LEFT JOIN TAMIA.ResultadoVisita RV WITH (NOLOCK) ON RV.iIdResultadoVisita = V.iIdResultadoVisita
            WHERE V.iIdEmpresa = @iIdEmpresa AND V.bDeleted = 0
              AND V.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
              AND (@iIdVendedor = 0 OR V.iIdUsuario = @iIdVendedor)
              AND (@iIdRuta = 0 OR V.iIdRuta = @iIdRuta)
            GROUP BY V.iIdUsuario
        ),
        Prog AS
        (
            SELECT VP.iIdUsuario, COUNT(DISTINCT VP.iIdCliente) AS iAsignados
            FROM TAMIA.VisitaProgramada VP WITH (NOLOCK)
            WHERE VP.iIdEmpresa = @iIdEmpresa AND VP.bDeleted = 0
              AND VP.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
              AND (@iIdVendedor = 0 OR VP.iIdUsuario = @iIdVendedor)
            GROUP BY VP.iIdUsuario
        ),
        Ped AS
        (
            SELECT
                P.iIdUsuario,
                MAX(P.iIdRuta) AS iIdRuta,
                COUNT(1) AS iPedidos,
                SUM(P.mTotal) AS mVenta
            FROM TAMIA.Pedido P WITH (NOLOCK)
            WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
              AND P.vchTipoVenta IN ('PRESALE','ROUTESALE')
              AND P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
              AND (@iIdVendedor = 0 OR P.iIdUsuario = @iIdVendedor)
              AND (@iIdRuta = 0 OR P.iIdRuta = @iIdRuta)
            GROUP BY P.iIdUsuario
        ),
        Cob AS
        (
            SELECT C.iIdUsuario, SUM(C.mMonto) AS mCobranza
            FROM TAMIA.Cobranza C WITH (NOLOCK)
            WHERE C.iIdEmpresa = @iIdEmpresa AND C.bEnabled = 1 AND C.bDeleted = 0
              AND C.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
              AND (@iIdVendedor = 0 OR C.iIdUsuario = @iIdVendedor)
            GROUP BY C.iIdUsuario
        ),
        Mer AS
        (
            SELECT P.iIdUsuario,
                   SUM(CASE WHEN MD.vchTipo = 'ullage' THEN PD.mTotal ELSE 0 END) AS mMerma,
                   SUM(CASE WHEN MD.vchTipo = 'return' OR P.vchTipoVenta = 'RETURNSALE' THEN PD.mTotal ELSE 0 END) AS mDev
            FROM TAMIA.Pedido P WITH (NOLOCK)
            INNER JOIN TAMIA.PedidoDetalle PD WITH (NOLOCK) ON PD.iIdPedido = P.iIdPedido
            LEFT JOIN TAMIA.MotivoDevolucion MD WITH (NOLOCK) ON MD.iIdMotivoDevolucion = PD.iIdMotivoDevolucion
            WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
              AND P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
              AND (@iIdVendedor = 0 OR P.iIdUsuario = @iIdVendedor)
            GROUP BY P.iIdUsuario
        ),
        Dist AS
        (
            SELECT D.iIdUsuario, SUM(D.dcKmRecorridos) AS dcKm
            FROM TAMIA.UsuarioDistanciaDiaria D WITH (NOLOCK)
            WHERE D.iIdEmpresa = @iIdEmpresa
              AND D.dtFecha BETWEEN @dtFechaInicio AND @dtFechaFin
              AND (@iIdVendedor = 0 OR D.iIdUsuario = @iIdVendedor)
            GROUP BY D.iIdUsuario
        ),
        Meta AS
        (
            SELECT M.iIdUsuario, SUM(M.mMeta) AS mMeta
            FROM TAMIA.MetaVenta M WITH (NOLOCK)
            WHERE M.iIdEmpresa = @iIdEmpresa AND M.bDeleted = 0
              AND M.dtInicio <= @dtFechaFin
              AND (@iIdVendedor = 0 OR M.iIdUsuario = @iIdVendedor)
            GROUP BY M.iIdUsuario
        )
        INSERT INTO #Result
        (
            vchTipoRegistro, iIdVendedor, vchVendedor, iIdRuta, vchRuta,
            iClientesVisitados, iClientesAsignados, iPedidos, mVenta, mMeta, dcPctAvanceMeta,
            dcEfectividadPct, mTicketPromedio, mMerma, dcPctMerma, mDevolucion, mCobranza,
            iMinutosVisitaPromedio, dcPctGeocercaOk, dcKmRecorridos, vchSemaforo
        )
        SELECT
            'VENDEDOR',
            U.iIdUsuario,
            U.vchNombre,
            ISNULL(Ped.iIdRuta, 0),
            CASE WHEN ISNULL(Ped.iIdRuta, 0) = 0 THEN U.vchNombre ELSE CONCAT('Ruta ', Ped.iIdRuta) END,
            ISNULL(Vis.iClientesVisitados, 0),
            ISNULL(Prog.iAsignados, 0),
            ISNULL(Ped.iPedidos, 0),
            ISNULL(Ped.mVenta, 0),
            ISNULL(Meta.mMeta, 0),
            CASE WHEN ISNULL(Meta.mMeta, 0) = 0 THEN 0 ELSE (ISNULL(Ped.mVenta, 0) / NULLIF(Meta.mMeta, 0)) * 100 END,
            CASE WHEN ISNULL(Vis.iVisitas, 0) = 0 THEN 0 ELSE (CAST(Vis.iVisitasEf AS DECIMAL(18,4)) / NULLIF(Vis.iVisitas, 0)) * 100 END,
            CASE WHEN ISNULL(Ped.iPedidos, 0) = 0 THEN 0 ELSE Ped.mVenta / Ped.iPedidos END,
            ISNULL(Mer.mMerma, 0),
            CASE WHEN ISNULL(Ped.mVenta, 0) = 0 THEN 0 ELSE (ISNULL(Mer.mMerma, 0) / NULLIF(Ped.mVenta, 0)) * 100 END,
            ISNULL(Mer.mDev, 0),
            ISNULL(Cob.mCobranza, 0),
            CAST(ISNULL(Vis.dcMinProm, 0) AS INT),
            ISNULL(Vis.dcGeo, 0),
            ISNULL(Dist.dcKm, 0),
            CASE
                WHEN ISNULL(Vis.iVisitas, 0) > 0 AND (CAST(Vis.iVisitasEf AS DECIMAL(18,4)) / NULLIF(Vis.iVisitas, 0)) * 100 >= 80
                     AND ISNULL(Mer.mMerma, 0) <= ISNULL(Ped.mVenta, 0) * 0.035 THEN 'Sobresaliente'
                WHEN ISNULL(Vis.iVisitas, 0) > 0 AND (CAST(Vis.iVisitasEf AS DECIMAL(18,4)) / NULLIF(Vis.iVisitas, 0)) * 100 < 65
                     OR ISNULL(Mer.mMerma, 0) > ISNULL(Ped.mVenta, 0) * 0.05 THEN 'Requiere atención'
                ELSE 'En ritmo'
            END
        FROM TAMIA.Usuario U WITH (NOLOCK)
        LEFT JOIN Vis ON Vis.iIdUsuario = U.iIdUsuario
        LEFT JOIN Prog ON Prog.iIdUsuario = U.iIdUsuario
        LEFT JOIN Ped ON Ped.iIdUsuario = U.iIdUsuario
        LEFT JOIN Cob ON Cob.iIdUsuario = U.iIdUsuario
        LEFT JOIN Mer ON Mer.iIdUsuario = U.iIdUsuario
        LEFT JOIN Dist ON Dist.iIdUsuario = U.iIdUsuario
        LEFT JOIN Meta ON Meta.iIdUsuario = U.iIdUsuario
        WHERE U.iIdEmpresa = @iIdEmpresa AND U.bEnabled = 1 AND U.bDeleted = 0
          AND (@iIdVendedor = 0 OR U.iIdUsuario = @iIdVendedor)
          AND (Vis.iIdUsuario IS NOT NULL OR Ped.iIdUsuario IS NOT NULL);

        INSERT INTO #Result (vchTipoRegistro, vchMotivoSinVenta, iCantidadMotivo)
        SELECT 'MOTIVO', ISNULL(NULLIF(RV.vchDescripcion, ''), 'Sin resultado'), COUNT(1)
        FROM TAMIA.Visita V WITH (NOLOCK)
        LEFT JOIN TAMIA.ResultadoVisita RV WITH (NOLOCK) ON RV.iIdResultadoVisita = V.iIdResultadoVisita
        WHERE V.iIdEmpresa = @iIdEmpresa AND V.bDeleted = 0
          AND V.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
          AND (@iIdVendedor = 0 OR V.iIdUsuario = @iIdVendedor)
          AND (@iIdRuta = 0 OR V.iIdRuta = @iIdRuta)
          AND ISNULL(RV.bEfectivo, 0) = 0
        GROUP BY ISNULL(NULLIF(RV.vchDescripcion, ''), 'Sin resultado');

        IF NOT EXISTS (SELECT 1 FROM #Result)
            INSERT INTO #Result (bResult, vchMessage) VALUES (0, 'No hay desempeño en el periodo.');
    END TRY
    BEGIN CATCH
        INSERT INTO #Result (bResult, vchMessage)
        VALUES (0, CONCAT(ERROR_PROCEDURE(), ': ', ERROR_MESSAGE(), ' - Línea ', ERROR_LINE()));
    END CATCH;

    SELECT * FROM #Result;
    DROP TABLE #Result;
END
GO
