/*
================================================================================
  AguasMirador — Continuación script inicial
  Archivo: database/02_indices_tvp_y_sps.sql
  Requiere: 01_schema_y_sps_iniciales.sql (esquema TAMIA + tablas)
  Secciones: 3. Índices/FKs  4. DT*  5. SPs  6. Seed
================================================================================
*/

SET NOCOUNT ON;
GO

/* ============================================================================
   3. ÍNDICES Y RELACIONES
============================================================================ */

/* FKs lógicas (soft) — se documentan; Engrama a menudo evita FK rígidas en espejo.
   Aquí se agregan FK solo donde el destino es local y estable. */

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TAMIA_ProductoAtributo_Producto')
BEGIN
    ALTER TABLE TAMIA.ProductoAtributo
    ADD CONSTRAINT FK_TAMIA_ProductoAtributo_Producto
        FOREIGN KEY (iIdProducto) REFERENCES TAMIA.Producto(iIdProducto);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TAMIA_PedidoDetalle_Pedido')
BEGIN
    ALTER TABLE TAMIA.PedidoDetalle
    ADD CONSTRAINT FK_TAMIA_PedidoDetalle_Pedido
        FOREIGN KEY (iIdPedido) REFERENCES TAMIA.Pedido(iIdPedido);
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_TAMIA_IaHallazgo_Analisis')
BEGIN
    ALTER TABLE TAMIA.IaHallazgo
    ADD CONSTRAINT FK_TAMIA_IaHallazgo_Analisis
        FOREIGN KEY (iIdAnalisisIACache) REFERENCES TAMIA.AnalisisIACache(iIdAnalisisIACache);
END
GO

/* Índices analíticos */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TAMIA_Pedido_FechaNegocio' AND object_id = OBJECT_ID(N'TAMIA.Pedido'))
    CREATE INDEX IX_TAMIA_Pedido_FechaNegocio ON TAMIA.Pedido (iIdEmpresa, dtFechaNegocio, bDeleted)
    INCLUDE (iIdUsuario, iIdRuta, iIdCliente, vchTipoVenta, mTotal, iHoraNegocio);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TAMIA_Pedido_UsuarioFecha' AND object_id = OBJECT_ID(N'TAMIA.Pedido'))
    CREATE INDEX IX_TAMIA_Pedido_UsuarioFecha ON TAMIA.Pedido (iIdEmpresa, iIdUsuario, dtFechaNegocio)
    INCLUDE (mTotal, vchTipoVenta, bDeleted, iIdRuta);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TAMIA_PedidoDetalle_Pedido' AND object_id = OBJECT_ID(N'TAMIA.PedidoDetalle'))
    CREATE INDEX IX_TAMIA_PedidoDetalle_Pedido ON TAMIA.PedidoDetalle (iIdPedido)
    INCLUDE (iIdProducto, dcCantidad, mTotal, bDevolucion, iIdMotivoDevolucion, mPrecio, dcCantidadEntregada);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TAMIA_Cobranza_Fecha' AND object_id = OBJECT_ID(N'TAMIA.Cobranza'))
    CREATE INDEX IX_TAMIA_Cobranza_Fecha ON TAMIA.Cobranza (iIdEmpresa, dtFechaNegocio, bEnabled, bDeleted)
    INCLUDE (iIdUsuario, iIdCliente, vchTipoPago, mMonto);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TAMIA_Visita_FechaUsuario' AND object_id = OBJECT_ID(N'TAMIA.Visita'))
    CREATE INDEX IX_TAMIA_Visita_FechaUsuario ON TAMIA.Visita (iIdEmpresa, dtFechaNegocio, iIdUsuario, bDeleted)
    INCLUDE (iIdResultadoVisita, bDentroGeocerca, iMinutosDuracion, iIdCliente);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TAMIA_Ruta_FechaUsuario' AND object_id = OBJECT_ID(N'TAMIA.Ruta'))
    CREATE INDEX IX_TAMIA_Ruta_FechaUsuario ON TAMIA.Ruta (iIdEmpresa, dtFechaNegocio, iIdUsuario, bDeleted)
    INCLUDE (bCerrada, bCancelada);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TAMIA_ResVentaDiaria_Fecha' AND object_id = OBJECT_ID(N'TAMIA.ResVentaDiaria'))
    CREATE INDEX IX_TAMIA_ResVentaDiaria_Fecha ON TAMIA.ResVentaDiaria (iIdEmpresa, dtFecha, iIdUsuario, iIdRuta);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TAMIA_ResVentaHora_Fecha' AND object_id = OBJECT_ID(N'TAMIA.ResVentaHora'))
    CREATE INDEX IX_TAMIA_ResVentaHora_Fecha ON TAMIA.ResVentaHora (iIdEmpresa, dtFecha, iHora, iIdRuta);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TAMIA_AnalisisIACache_Clave' AND object_id = OBJECT_ID(N'TAMIA.AnalisisIACache'))
    CREATE INDEX IX_TAMIA_AnalisisIACache_Clave ON TAMIA.AnalisisIACache (iIdEmpresa, vchClaveCache, vchHashEntrada, bVigente)
    INCLUDE (dtExpiracionUtc, dtGeneradoUtc, vchTipo);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TAMIA_Alerta_EstadoFecha' AND object_id = OBJECT_ID(N'TAMIA.Alerta'))
    CREATE INDEX IX_TAMIA_Alerta_EstadoFecha ON TAMIA.Alerta (iIdEmpresa, vchEstado, dtFechaNegocio)
    INCLUDE (vchSeveridad, vchCategoria, vchDescripcion);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TAMIA_SyncPayload_RecursoHandy' AND object_id = OBJECT_ID(N'TAMIA.SyncPayload'))
    CREATE INDEX IX_TAMIA_SyncPayload_RecursoHandy ON TAMIA.SyncPayload (iIdEmpresa, vchRecurso, biIdHandy, vchHashJson);
GO

PRINT 'Sección 3: índices y FKs listos.';
GO

/* ============================================================================
   4. TIPOS DE TABLA (DT*)
============================================================================ */

IF NOT EXISTS (SELECT 1 FROM sys.types t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAMIA' AND t.name = N'DTPedidoDetalle' AND t.is_table_type = 1)
BEGIN
    CREATE TYPE TAMIA.DTPedidoDetalle AS TABLE
    (
        biIdHandyItem       BIGINT NOT NULL,
        iIdProducto         INT NOT NULL,
        vchProductoCodigo   VARCHAR(50) NOT NULL,
        dcCantidad          DECIMAL(18,4) NOT NULL,
        dcCantidadEntregada DECIMAL(18,4) NOT NULL,
        mPrecio             MONEY NOT NULL,
        mDescuento          MONEY NOT NULL,
        mTotal              MONEY NOT NULL,
        bDevolucion         BIT NOT NULL,
        iIdMotivoDevolucion INT NOT NULL
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.types t INNER JOIN sys.schemas s ON t.schema_id = s.schema_id WHERE s.name = N'TAMIA' AND t.name = N'DTIaHallazgo' AND t.is_table_type = 1)
BEGIN
    CREATE TYPE TAMIA.DTIaHallazgo AS TABLE
    (
        iOrden              INT NOT NULL,
        vchSeccion          VARCHAR(80) NOT NULL,
        vchSeveridad        VARCHAR(20) NOT NULL,
        vchCategoria        VARCHAR(40) NOT NULL,
        vchTexto            VARCHAR(1000) NOT NULL,
        vchEntidadTipo      VARCHAR(40) NOT NULL,
        iIdEntidad          INT NOT NULL
    );
END
GO

PRINT 'Sección 4: DT* listos.';
GO

/* ============================================================================
   5. STORED PROCEDURES
============================================================================ */

/* --------------------------------------------------------------------------
   spGetDashboardEstadoGeneral
   Tab 1: KPIs + serie (hora/día) + barras ruta + alertas
   vchTipoRegistro: KPI | SERIE | RUTA | ALERTA
--------------------------------------------------------------------------- */
IF OBJECT_ID(N'TAMIA.spGetDashboardEstadoGeneral') IS NULL
    EXEC(N'CREATE PROCEDURE TAMIA.spGetDashboardEstadoGeneral AS SET NOCOUNT ON;');
GO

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
** Creador:      AguasMirador / Engrama
** Propósito:    Resumen Estado General del dashboard (KPIs, serie, rutas, alertas).
** Actualizado:  2026-12-04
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

        /* --- Totales periodo actual --- */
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

        /* Fallback: RETURNSALE completo como devolución si no hay motivo tipado */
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

        /* Periodo anterior (bruta simplificada para variación) */
        DECLARE @mVentaBrutaPrev MONEY = 0;
        SELECT @mVentaBrutaPrev = ISNULL(SUM(P.mTotal), 0)
        FROM TAMIA.Pedido P WITH (NOLOCK)
        WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
          AND P.vchTipoVenta IN ('PRESALE','ROUTESALE')
          AND P.dtFechaNegocio BETWEEN @dtPrevIni AND @dtPrevFin
          AND (@iIdRuta = 0 OR P.iIdRuta = @iIdRuta)
          AND (@iIdVendedor = 0 OR P.iIdUsuario = @iIdVendedor);

        DECLARE @dcVarVenta DECIMAL(9,4) =
            CASE WHEN @mVentaBrutaPrev = 0 THEN 0
                 ELSE CAST(((@mVentaNeta - (@mVentaBrutaPrev * 0.95)) / NULLIF(@mVentaBrutaPrev, 0)) * 100.0 AS DECIMAL(9,4))
            END;

        /* KPI rows */
        INSERT INTO #Result (vchTipoRegistro, vchClave, vchEtiqueta, mValor, mValorSecundario, dcValor, dcVariacionPct, iEntero, vchSubtitulo, dtUltimaSyncUtc, bGranularidadHora)
        VALUES
        ('KPI', 'VENTA_NETA', 'Venta neta', @mVentaNeta, @mVentaBruta, 0, @dcVarVenta, @iPedidos,
            CONCAT('Bruta $', CONVERT(VARCHAR(30), @mVentaBruta), ' · ', @iPedidos, ' pedidos'), @dtUltimaSync, @bUnDia),
        ('KPI', 'LITROS', 'Litros vendidos', 0, 0, @dcLitros, 0, 0, 'volumen operativo', @dtUltimaSync, @bUnDia),
        ('KPI', 'COBRANZA', 'Cobranza', @mCobranza, @mCobEf, CASE WHEN @mVentaNeta = 0 THEN 0 ELSE (@mCobranza / NULLIF(@mVentaNeta, 0)) * 100 END, 0, 0,
            CONCAT('Efectivo $', CONVERT(VARCHAR(30), @mCobEf), ' · Transf $', CONVERT(VARCHAR(30), @mCobTr)), @dtUltimaSync, @bUnDia),
        ('KPI', 'DEVOLUCION', 'Devolución', @mDevolucion, 0, CASE WHEN @mVentaBruta = 0 THEN 0 ELSE (@mDevolucion / NULLIF(@mVentaBruta, 0)) * 100 END, 0, 0, 'motivo return', @dtUltimaSync, @bUnDia),
        ('KPI', 'MERMA', 'Merma', @mMerma, 0, CASE WHEN @mVentaBruta = 0 THEN 0 ELSE (@mMerma / NULLIF(@mVentaBruta, 0)) * 100 END, 0, 0, 'motivo ullage', @dtUltimaSync, @bUnDia),
        ('KPI', 'EFECTIVIDAD', 'Efectividad visitas', 0, 0, CASE WHEN @iVisitas = 0 THEN 0 ELSE (CAST(@iVisitasEf AS DECIMAL(18,4)) / NULLIF(@iVisitas, 0)) * 100 END, 0, @iVisitas,
            CONCAT(@iVisitasEf, ' de ', @iVisitas, ' con venta'), @dtUltimaSync, @bUnDia),
        ('KPI', 'TICKET', 'Ticket promedio', CASE WHEN @iPedidosEf = 0 THEN 0 ELSE @mVentaNeta / @iPedidosEf END, 0, 0, 0, @iPedidosEf, 'venta neta / pedidos efectivos', @dtUltimaSync, @bUnDia),
        ('KPI', 'FILL_RATE', 'Nivel de servicio', 0, 0, CASE WHEN @mVentaBruta = 0 THEN 0 ELSE (@mVentaEntregada / NULLIF(@mVentaBruta, 0)) * 100 END, 0, 0, 'entregado / levantado', @dtUltimaSync, @bUnDia),
        ('KPI', 'META', 'Avance vs. meta', @mMeta, @mVentaNeta, CASE WHEN @mMeta = 0 THEN 0 ELSE (@mVentaNeta / NULLIF(@mMeta, 0)) * 100 END, 0, 0, 'prorrateo pendiente en Worker', @dtUltimaSync, @bUnDia);

        /* Serie */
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

            /* enriquecer devolución/merma por hora en mValorSecundario / dcValor */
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
                'SERIE', 'DIA', CONVERT(VARCHAR(10), D.dtFecha, 103),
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
        END

        /* Barras por ruta */
        INSERT INTO #Result (vchTipoRegistro, vchClave, vchEtiqueta, mValor, mValorSecundario, vchSubtitulo, dtUltimaSyncUtc, bGranularidadHora)
        SELECT
            'RUTA', 'RUTA', ISNULL(U.vchNombre, CONCAT('Ruta ', P.iIdRuta)),
            SUM(CASE WHEN P.vchTipoVenta IN ('PRESALE','ROUTESALE') THEN P.mTotal ELSE 0 END),
            ISNULL((
                SELECT SUM(PD.mTotal)
                FROM TAMIA.Pedido P2 WITH (NOLOCK)
                INNER JOIN TAMIA.PedidoDetalle PD WITH (NOLOCK) ON PD.iIdPedido = P2.iIdPedido
                LEFT JOIN TAMIA.MotivoDevolucion MD WITH (NOLOCK) ON MD.iIdMotivoDevolucion = PD.iIdMotivoDevolucion
                WHERE P2.iIdEmpresa = @iIdEmpresa AND P2.bDeleted = 0 AND P2.iIdRuta = P.iIdRuta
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
        GROUP BY P.iIdRuta, U.vchNombre;

        /* Alertas abiertas del rango */
        INSERT INTO #Result (vchTipoRegistro, vchClave, vchEtiqueta, vchSeveridad, vchCategoria, vchDescripcion, iIdAlerta, vchEstadoAlerta, dtUltimaSyncUtc, bGranularidadHora)
        SELECT
            'ALERTA', 'ALERTA', A.vchCategoria, A.vchSeveridad, A.vchCategoria, A.vchDescripcion,
            A.iIdAlerta, A.vchEstado, @dtUltimaSync, @bUnDia
        FROM TAMIA.Alerta A WITH (NOLOCK)
        WHERE A.iIdEmpresa = @iIdEmpresa
          AND A.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
          AND A.vchEstado = 'Abierta';

        IF NOT EXISTS (SELECT 1 FROM #Result)
        BEGIN
            INSERT INTO #Result (bResult, vchMessage) VALUES (0, 'No se encontraron registros para el periodo.');
        END
    END TRY
    BEGIN CATCH
        INSERT INTO #Result (bResult, vchMessage)
        VALUES (0, CONCAT(ERROR_PROCEDURE(), ': ', ERROR_MESSAGE(), ' - Línea ', ERROR_LINE()));
    END CATCH;

    SELECT * FROM #Result;
    DROP TABLE #Result;
END
GO

/* --------------------------------------------------------------------------
   spGetMetricasMercadoYMerma — Tab 2
--------------------------------------------------------------------------- */
IF OBJECT_ID(N'TAMIA.spGetMetricasMercadoYMerma') IS NULL
    EXEC(N'CREATE PROCEDURE TAMIA.spGetMetricasMercadoYMerma AS SET NOCOUNT ON;');
GO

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
** Propósito: Ventas/mermas por sabor/presentación y venta por giro de cliente.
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
        dcLitros            DECIMAL(18,4) DEFAULT (0),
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
            SUM(CASE WHEN PD.bDevolucion = 0 THEN PD.dcCantidad * ISNULL(PA.dcLitrosPorUnidad, 0) ELSE 0 END),
            SUM(CASE WHEN PD.bDevolucion = 0 THEN PD.mTotal ELSE 0 END),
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

/* --------------------------------------------------------------------------
   spGetDesempenoVendedoresRutas — Tab 3
--------------------------------------------------------------------------- */
IF OBJECT_ID(N'TAMIA.spGetDesempenoVendedoresRutas') IS NULL
    EXEC(N'CREATE PROCEDURE TAMIA.spGetDesempenoVendedoresRutas AS SET NOCOUNT ON;');
GO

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
            CONCAT('Ruta ', ISNULL(Ped.iIdRuta, 0)),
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

        /* Motivos sin venta */
        INSERT INTO #Result (vchTipoRegistro, vchMotivoSinVenta, iCantidadMotivo)
        SELECT
            'MOTIVO',
            ISNULL(RV.vchDescripcion, 'Sin resultado'),
            COUNT(1)
        FROM TAMIA.Visita V WITH (NOLOCK)
        LEFT JOIN TAMIA.ResultadoVisita RV WITH (NOLOCK) ON RV.iIdResultadoVisita = V.iIdResultadoVisita
        WHERE V.iIdEmpresa = @iIdEmpresa AND V.bDeleted = 0
          AND V.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
          AND (@iIdVendedor = 0 OR V.iIdUsuario = @iIdVendedor)
          AND (@iIdRuta = 0 OR V.iIdRuta = @iIdRuta)
          AND ISNULL(RV.bEfectivo, 0) = 0
        GROUP BY ISNULL(RV.vchDescripcion, 'Sin resultado');

        IF NOT EXISTS (SELECT 1 FROM #Result)
            INSERT INTO #Result (bResult, vchMessage) VALUES (0, 'No se encontró desempeño para el periodo.');
    END TRY
    BEGIN CATCH
        INSERT INTO #Result (bResult, vchMessage)
        VALUES (0, CONCAT(ERROR_PROCEDURE(), ': ', ERROR_MESSAGE(), ' - Línea ', ERROR_LINE()));
    END CATCH;

    SELECT * FROM #Result;
    DROP TABLE #Result;
END
GO

/* --------------------------------------------------------------------------
   spGetResumenOperativoMedioDia — Copiloto MCP
--------------------------------------------------------------------------- */
IF OBJECT_ID(N'TAMIA.spGetResumenOperativoMedioDia') IS NULL
    EXEC(N'CREATE PROCEDURE TAMIA.spGetResumenOperativoMedioDia AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAMIA.spGetResumenOperativoMedioDia
(
    @iIdEmpresa INT,
    @dtFecha    DATE = NULL,
    @iIdVendedor INT = 0
)
AS
BEGIN
    SET NOCOUNT ON;
    IF @dtFecha IS NULL SET @dtFecha = CAST(SYSUTCDATETIME() AT TIME ZONE 'UTC' AT TIME ZONE 'Central Standard Time (Mexico)' AS DATE);

    CREATE TABLE #Result
    (
        bResult             BIT DEFAULT (1),
        vchMessage          VARCHAR(500) DEFAULT (''),
        iIdVendedor         INT DEFAULT (0),
        vchVendedor         VARCHAR(150) DEFAULT (''),
        mVentaDia           MONEY DEFAULT (0),
        iPedidosDia         INT DEFAULT (0),
        mCobranzaDia        MONEY DEFAULT (0),
        iVisitasDia         INT DEFAULT (0),
        dtUltimoCheckInUtc  DATETIME2(0) DEFAULT ('1900-01-01'),
        dcUltimaLat         DECIMAL(9,6) DEFAULT (0),
        dcUltimaLon         DECIMAL(9,6) DEFAULT (0),
        bRutaAbierta        BIT DEFAULT (0),
        iIdRuta             INT DEFAULT (0),
        vchResumenTexto     VARCHAR(500) DEFAULT ('')
    );

    BEGIN TRY
        INSERT INTO #Result
        (
            iIdVendedor, vchVendedor, mVentaDia, iPedidosDia, mCobranzaDia, iVisitasDia,
            dtUltimoCheckInUtc, dcUltimaLat, dcUltimaLon, bRutaAbierta, iIdRuta, vchResumenTexto
        )
        SELECT
            U.iIdUsuario,
            U.vchNombre,
            ISNULL((SELECT SUM(P.mTotal) FROM TAMIA.Pedido P WITH (NOLOCK)
                    WHERE P.iIdEmpresa = @iIdEmpresa AND P.iIdUsuario = U.iIdUsuario AND P.bDeleted = 0
                      AND P.vchTipoVenta IN ('PRESALE','ROUTESALE') AND P.dtFechaNegocio = @dtFecha), 0),
            ISNULL((SELECT COUNT(1) FROM TAMIA.Pedido P WITH (NOLOCK)
                    WHERE P.iIdEmpresa = @iIdEmpresa AND P.iIdUsuario = U.iIdUsuario AND P.bDeleted = 0
                      AND P.vchTipoVenta IN ('PRESALE','ROUTESALE') AND P.dtFechaNegocio = @dtFecha), 0),
            ISNULL((SELECT SUM(C.mMonto) FROM TAMIA.Cobranza C WITH (NOLOCK)
                    WHERE C.iIdEmpresa = @iIdEmpresa AND C.iIdUsuario = U.iIdUsuario AND C.bEnabled = 1 AND C.bDeleted = 0
                      AND C.dtFechaNegocio = @dtFecha), 0),
            ISNULL((SELECT COUNT(1) FROM TAMIA.Visita V WITH (NOLOCK)
                    WHERE V.iIdEmpresa = @iIdEmpresa AND V.iIdUsuario = U.iIdUsuario AND V.bDeleted = 0
                      AND V.dtFechaNegocio = @dtFecha), 0),
            ISNULL((SELECT TOP 1 V.dtInicioUtc FROM TAMIA.Visita V WITH (NOLOCK)
                    WHERE V.iIdEmpresa = @iIdEmpresa AND V.iIdUsuario = U.iIdUsuario AND V.bDeleted = 0
                      AND V.dtFechaNegocio = @dtFecha ORDER BY V.dtInicioUtc DESC), '1900-01-01'),
            ISNULL((SELECT TOP 1 V.dcLatitud FROM TAMIA.Visita V WITH (NOLOCK)
                    WHERE V.iIdEmpresa = @iIdEmpresa AND V.iIdUsuario = U.iIdUsuario AND V.bDeleted = 0
                      AND V.dtFechaNegocio = @dtFecha ORDER BY V.dtInicioUtc DESC), 0),
            ISNULL((SELECT TOP 1 V.dcLongitud FROM TAMIA.Visita V WITH (NOLOCK)
                    WHERE V.iIdEmpresa = @iIdEmpresa AND V.iIdUsuario = U.iIdUsuario AND V.bDeleted = 0
                      AND V.dtFechaNegocio = @dtFecha ORDER BY V.dtInicioUtc DESC), 0),
            ISNULL((SELECT TOP 1 CASE WHEN R.bCerrada = 0 AND R.bCancelada = 0 THEN 1 ELSE 0 END
                    FROM TAMIA.Ruta R WITH (NOLOCK)
                    WHERE R.iIdEmpresa = @iIdEmpresa AND R.iIdUsuario = U.iIdUsuario AND R.bDeleted = 0
                      AND R.dtFechaNegocio = @dtFecha ORDER BY R.iIdRuta DESC), 0),
            ISNULL((SELECT TOP 1 R.iIdRuta FROM TAMIA.Ruta R WITH (NOLOCK)
                    WHERE R.iIdEmpresa = @iIdEmpresa AND R.iIdUsuario = U.iIdUsuario AND R.bDeleted = 0
                      AND R.dtFechaNegocio = @dtFecha ORDER BY R.iIdRuta DESC), 0),
            ''
        FROM TAMIA.Usuario U WITH (NOLOCK)
        WHERE U.iIdEmpresa = @iIdEmpresa AND U.bEnabled = 1 AND U.bDeleted = 0
          AND (@iIdVendedor = 0 OR U.iIdUsuario = @iIdVendedor);

        UPDATE #Result
        SET vchResumenTexto = CONCAT(
            vchVendedor, ': venta $', CONVERT(VARCHAR(30), mVentaDia),
            ' (', iPedidosDia, ' pedidos), cobranza $', CONVERT(VARCHAR(30), mCobranzaDia),
            ', visitas ', iVisitasDia,
            CASE WHEN bRutaAbierta = 1 THEN ', ruta abierta' ELSE ', sin ruta abierta' END, '.');

        IF NOT EXISTS (SELECT 1 FROM #Result)
            INSERT INTO #Result (bResult, vchMessage) VALUES (0, 'Sin actividad operativa para la fecha.');
    END TRY
    BEGIN CATCH
        INSERT INTO #Result (bResult, vchMessage)
        VALUES (0, CONCAT(ERROR_PROCEDURE(), ': ', ERROR_MESSAGE(), ' - Línea ', ERROR_LINE()));
    END CATCH;

    SELECT * FROM #Result;
    DROP TABLE #Result;
END
GO

/* --------------------------------------------------------------------------
   spSaveAnalisisIACache
--------------------------------------------------------------------------- */
IF OBJECT_ID(N'TAMIA.spSaveAnalisisIACache') IS NULL
    EXEC(N'CREATE PROCEDURE TAMIA.spSaveAnalisisIACache AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAMIA.spSaveAnalisisIACache
(
    @iIdEmpresa         INT,
    @vchTipo            VARCHAR(40),
    @vchClaveCache      VARCHAR(200),
    @vchHashEntrada     VARCHAR(64),
    @dtFechaInicio      DATE,
    @dtFechaFin         DATE,
    @iIdRuta            INT = 0,
    @iIdVendedor        INT = 0,
    @vchProveedor       VARCHAR(40),
    @vchModelo          VARCHAR(80),
    @iTokensEntrada     INT,
    @iTokensSalida      INT,
    @mCostoEstimado     MONEY,
    @nvchJsonEntrada    NVARCHAR(MAX),
    @nvchJsonSalida     NVARCHAR(MAX),
    @vchResumenCorto    VARCHAR(500),
    @dtExpiracionUtc    DATETIME2(0),
    @Hallazgos          TAMIA.DTIaHallazgo READONLY
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @trancount INT = -1, @vchError VARCHAR(200) = '';
    DECLARE @iIdAnalisisIACache BIGINT = -1;

    DECLARE @Result TABLE
    (
        bResult BIT DEFAULT (1),
        vchMessage VARCHAR(500) DEFAULT (''),
        iIdAnalisisIACache BIGINT DEFAULT (-1)
    );

    BEGIN TRY
        SET XACT_ABORT ON;
        SET @trancount = @@TRANCOUNT;
        IF @trancount > 0 SAVE TRANSACTION spSaveAnalisisIACache; ELSE BEGIN TRANSACTION;

        /* Invalidar caché previa misma clave/hash vigente */
        UPDATE TAMIA.AnalisisIACache WITH (ROWLOCK)
        SET bVigente = 0
        WHERE iIdEmpresa = @iIdEmpresa
          AND vchClaveCache = @vchClaveCache
          AND bVigente = 1;

        INSERT INTO TAMIA.AnalisisIACache
        (
            iIdEmpresa, vchTipo, vchClaveCache, vchHashEntrada, dtFechaInicio, dtFechaFin,
            iIdRuta, iIdVendedor, vchProveedor, vchModelo, iTokensEntrada, iTokensSalida,
            mCostoEstimado, nvchJsonEntrada, nvchJsonSalida, vchResumenCorto,
            dtGeneradoUtc, dtExpiracionUtc, bVigente
        )
        VALUES
        (
            @iIdEmpresa, @vchTipo, @vchClaveCache, @vchHashEntrada, @dtFechaInicio, @dtFechaFin,
            @iIdRuta, @iIdVendedor, @vchProveedor, @vchModelo, @iTokensEntrada, @iTokensSalida,
            @mCostoEstimado, ISNULL(@nvchJsonEntrada, N''), ISNULL(@nvchJsonSalida, N''), ISNULL(@vchResumenCorto, ''),
            SYSUTCDATETIME(), ISNULL(@dtExpiracionUtc, DATEADD(HOUR, 12, SYSUTCDATETIME())), 1
        );

        SET @iIdAnalisisIACache = SCOPE_IDENTITY();

        INSERT INTO TAMIA.IaHallazgo
        (
            iIdAnalisisIACache, iOrden, vchSeccion, vchSeveridad, vchCategoria,
            vchTexto, vchEntidadTipo, iIdEntidad
        )
        SELECT
            @iIdAnalisisIACache, H.iOrden, H.vchSeccion, H.vchSeveridad, H.vchCategoria,
            H.vchTexto, H.vchEntidadTipo, H.iIdEntidad
        FROM @Hallazgos H;

        IF @trancount = 0 COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        SELECT @vchError = CONVERT(VARCHAR(200), CONCAT('spSaveAnalisisIACache: ', ERROR_MESSAGE(), ' at line ', ERROR_LINE()));
        IF @trancount = 0 ROLLBACK TRANSACTION;
        ELSE IF @trancount <> -1 AND XACT_STATE() <> -1 ROLLBACK TRANSACTION spSaveAnalisisIACache;
    END CATCH;

    IF LEN(@vchError) > 0
        INSERT INTO @Result (bResult, vchMessage) VALUES (0, @vchError);
    ELSE
        INSERT INTO @Result (bResult, vchMessage, iIdAnalisisIACache) VALUES (1, '', @iIdAnalisisIACache);

    SELECT * FROM @Result;
END
GO

/* --------------------------------------------------------------------------
   spGetAnalisisIACache
--------------------------------------------------------------------------- */
IF OBJECT_ID(N'TAMIA.spGetAnalisisIACache') IS NULL
    EXEC(N'CREATE PROCEDURE TAMIA.spGetAnalisisIACache AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAMIA.spGetAnalisisIACache
(
    @iIdEmpresa     INT,
    @vchClaveCache  VARCHAR(200),
    @vchHashEntrada VARCHAR(64) = '',
    @vchTipo        VARCHAR(40) = ''
)
AS
BEGIN
    SET NOCOUNT ON;

    CREATE TABLE #Result
    (
        bResult             BIT DEFAULT (1),
        vchMessage          VARCHAR(500) DEFAULT (''),
        iIdAnalisisIACache  BIGINT DEFAULT (-1),
        vchTipo             VARCHAR(40) DEFAULT (''),
        vchClaveCache       VARCHAR(200) DEFAULT (''),
        vchHashEntrada      VARCHAR(64) DEFAULT (''),
        nvchJsonSalida      NVARCHAR(MAX) DEFAULT (N''),
        vchResumenCorto     VARCHAR(500) DEFAULT (''),
        vchProveedor        VARCHAR(40) DEFAULT (''),
        vchModelo           VARCHAR(80) DEFAULT (''),
        mCostoEstimado      MONEY DEFAULT (0),
        dtGeneradoUtc       DATETIME2(0) DEFAULT ('1900-01-01'),
        dtExpiracionUtc     DATETIME2(0) DEFAULT ('1900-01-01'),
        bVigente            BIT DEFAULT (0),
        bExpirado           BIT DEFAULT (0)
    );

    BEGIN TRY
        INSERT INTO #Result
        (
            iIdAnalisisIACache, vchTipo, vchClaveCache, vchHashEntrada, nvchJsonSalida,
            vchResumenCorto, vchProveedor, vchModelo, mCostoEstimado,
            dtGeneradoUtc, dtExpiracionUtc, bVigente, bExpirado
        )
        SELECT TOP 1
            A.iIdAnalisisIACache, A.vchTipo, A.vchClaveCache, A.vchHashEntrada, A.nvchJsonSalida,
            A.vchResumenCorto, A.vchProveedor, A.vchModelo, A.mCostoEstimado,
            A.dtGeneradoUtc, A.dtExpiracionUtc, A.bVigente,
            CASE WHEN A.dtExpiracionUtc < SYSUTCDATETIME() THEN 1 ELSE 0 END
        FROM TAMIA.AnalisisIACache A WITH (NOLOCK)
        WHERE A.iIdEmpresa = @iIdEmpresa
          AND A.vchClaveCache = @vchClaveCache
          AND A.bVigente = 1
          AND (@vchHashEntrada = '' OR A.vchHashEntrada = @vchHashEntrada)
          AND (@vchTipo = '' OR A.vchTipo = @vchTipo)
        ORDER BY A.dtGeneradoUtc DESC;

        IF NOT EXISTS (SELECT 1 FROM #Result WHERE iIdAnalisisIACache > 0)
            INSERT INTO #Result (bResult, vchMessage) VALUES (0, 'No hay caché IA vigente para la clave.');
        ELSE IF EXISTS (SELECT 1 FROM #Result WHERE bExpirado = 1)
            UPDATE #Result SET bResult = 0, vchMessage = 'Caché IA expirada.';
    END TRY
    BEGIN CATCH
        INSERT INTO #Result (bResult, vchMessage)
        VALUES (0, CONCAT(ERROR_PROCEDURE(), ': ', ERROR_MESSAGE(), ' - Línea ', ERROR_LINE()));
    END CATCH;

    SELECT * FROM #Result;
    DROP TABLE #Result;
END
GO

/* --------------------------------------------------------------------------
   spSaveHandySyncCursor — control Worker
--------------------------------------------------------------------------- */
IF OBJECT_ID(N'TAMIA.spSaveHandySyncCursor') IS NULL
    EXEC(N'CREATE PROCEDURE TAMIA.spSaveHandySyncCursor AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAMIA.spSaveHandySyncCursor
(
    @iIdEmpresa         INT,
    @vchRecurso         VARCHAR(50),
    @vchFiltroFecha     VARCHAR(50),
    @dtCursorUtc        DATETIME2(0),
    @iPagina            INT,
    @bBackfillCompleto  BIT,
    @vchHashEstado      VARCHAR(64)
)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @vchError VARCHAR(200) = '';
    DECLARE @iIdSyncCursor INT = -1;
    DECLARE @Result TABLE (bResult BIT DEFAULT(1), vchMessage VARCHAR(500) DEFAULT(''), iIdSyncCursor INT DEFAULT(-1));

    BEGIN TRY
        BEGIN TRANSACTION;

        IF EXISTS (SELECT 1 FROM TAMIA.SyncCursor WHERE iIdEmpresa = @iIdEmpresa AND vchRecurso = @vchRecurso)
        BEGIN
            UPDATE TAMIA.SyncCursor WITH (ROWLOCK)
            SET vchFiltroFecha = @vchFiltroFecha,
                dtCursorUtc = @dtCursorUtc,
                iPagina = @iPagina,
                bBackfillCompleto = @bBackfillCompleto,
                dtUltimaSyncUtc = SYSUTCDATETIME(),
                vchHashEstado = @vchHashEstado
            WHERE iIdEmpresa = @iIdEmpresa AND vchRecurso = @vchRecurso;

            SELECT @iIdSyncCursor = iIdSyncCursor
            FROM TAMIA.SyncCursor WHERE iIdEmpresa = @iIdEmpresa AND vchRecurso = @vchRecurso;
        END
        ELSE
        BEGIN
            INSERT INTO TAMIA.SyncCursor
            (iIdEmpresa, vchRecurso, vchFiltroFecha, dtCursorUtc, iPagina, bBackfillCompleto, dtUltimaSyncUtc, vchHashEstado)
            VALUES
            (@iIdEmpresa, @vchRecurso, @vchFiltroFecha, @dtCursorUtc, @iPagina, @bBackfillCompleto, SYSUTCDATETIME(), @vchHashEstado);
            SET @iIdSyncCursor = SCOPE_IDENTITY();
        END

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        SET @vchError = CONCAT(ERROR_PROCEDURE(), ': ', ERROR_MESSAGE());
    END CATCH;

    IF LEN(@vchError) > 0
        INSERT INTO @Result (bResult, vchMessage) VALUES (0, @vchError);
    ELSE
        INSERT INTO @Result (bResult, vchMessage, iIdSyncCursor) VALUES (1, '', @iIdSyncCursor);

    SELECT * FROM @Result;
END
GO

PRINT 'Sección 5: SPs creados/actualizados.';
GO

/* ============================================================================
   6. SEED MÍNIMO
============================================================================ */

IF NOT EXISTS (SELECT 1 FROM TAMIA.Empresa WHERE iIdEmpresa = 1)
BEGIN
    SET IDENTITY_INSERT TAMIA.Empresa ON;
    INSERT INTO TAMIA.Empresa (iIdEmpresa, vchNombre, vchRfc, bActivo)
    VALUES (1, 'Aguas Frescas El Mirador', '', 1);
    SET IDENTITY_INSERT TAMIA.Empresa OFF;
END
GO

MERGE TAMIA.CfgParametro AS T
USING (VALUES
    (1, 'UMBRAL_MERMA_PCT', '3.5', 'Meta máxima de merma % sobre venta bruta'),
    (1, 'RADIO_GEOCERCA_M', '150', 'Radio metros check-in válido'),
    (1, 'HORA_INICIO_JORNADA', '7', 'Hora inicio serie diaria'),
    (1, 'HORA_FIN_JORNADA', '19', 'Hora fin serie diaria'),
    (1, 'DIAS_CLIENTE_EN_RIESGO_FACTOR', '1.5', 'Factor sobre frecuencia promedio'),
    (1, 'DIAS_CLIENTE_PERDIDO', '60', 'Días sin compra = perdido'),
    (1, 'TZONA_HORARIA', 'America/Mexico_City', 'Zona horaria de negocio')
) AS S (iIdEmpresa, vchClave, vchValor, vchDescripcion)
ON T.iIdEmpresa = S.iIdEmpresa AND T.vchClave = S.vchClave
WHEN NOT MATCHED THEN
    INSERT (iIdEmpresa, vchClave, vchValor, vchDescripcion)
    VALUES (S.iIdEmpresa, S.vchClave, S.vchValor, S.vchDescripcion);
GO

MERGE TAMIA.AlertaRegla AS T
USING (VALUES
    (1, 'MERMA_ALTA', 'Merma ullage por encima del umbral', 'Merma', 'Alta', 3.5, 1),
    (1, 'PRECIO_CERO', 'Pedidos con precio unitario 0', 'Datos', 'Media', 0, 1),
    (1, 'SIN_GPS', 'Pedido/visita sin coordenada válida', 'GPS / Visita', 'Media', 0, 1),
    (1, 'FUERA_GEOCERCA', 'Check-in fuera de radio', 'GPS / Visita', 'Media', 150, 1),
    (1, 'CARTERA_VENCIDA', 'Saldo entrega supera días de crédito', 'Cobranza', 'Media', 0, 1)
) AS S (iIdEmpresa, vchCodigo, vchDescripcion, vchCategoria, vchSeveridad, dcUmbral, bActiva)
ON T.iIdEmpresa = S.iIdEmpresa AND T.vchCodigo = S.vchCodigo
WHEN NOT MATCHED THEN
    INSERT (iIdEmpresa, vchCodigo, vchDescripcion, vchCategoria, vchSeveridad, dcUmbral, bActiva)
    VALUES (S.iIdEmpresa, S.vchCodigo, S.vchDescripcion, S.vchCategoria, S.vchSeveridad, S.dcUmbral, S.bActiva);
GO

PRINT 'Sección 6: seed mínimo aplicado.';
PRINT '=== AguasMirador TAMIA script completo ===';
GO
