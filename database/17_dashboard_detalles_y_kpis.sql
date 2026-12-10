/* ============================================================================
  Dashboard detalles + KPIs (solo unidades, sin litros):
  - Estado General: agrega PROM_UNIDADES; omite META del set si mMeta=0 (opcional en UI).
  - spGetProductoDetalle / spGetRutaDetalle / spGetClienteDetalle / spGetPedidoTicket
  - spGetClientesCrecimiento: agrega iIdEntidad para drill-down
  Ejecutar en Engrama / schema TAMIA.
============================================================================ */
SET NOCOUNT ON;
GO

/* --- Clientes: iIdEntidad en resultset --- */
ALTER PROCEDURE TAMIA.spGetClientesCrecimiento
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
        bResult             BIT DEFAULT (1),
        vchMessage          VARCHAR(500) DEFAULT (''),
        vchTipoRegistro     VARCHAR(20) DEFAULT (''),
        vchClave            VARCHAR(80) DEFAULT (''),
        vchEtiqueta         VARCHAR(200) DEFAULT (''),
        vchSegmento         VARCHAR(120) DEFAULT (''),
        vchZona             VARCHAR(120) DEFAULT (''),
        vchVendedor         VARCHAR(150) DEFAULT (''),
        mValor              MONEY DEFAULT (0),
        dcValor             DECIMAL(18,4) DEFAULT (0),
        dcValorSecundario   DECIMAL(18,4) DEFAULT (0),
        iEntero             INT DEFAULT (0),
        iIdEntidad          INT DEFAULT (0), -- iIdCliente para PARETO/RIESGO
        vchEstado           VARCHAR(20) DEFAULT (''),
        vchSubtitulo        VARCHAR(200) DEFAULT ('')
    );

    BEGIN TRY
        DECLARE @dtHoy DATE = CAST(SYSUTCDATETIME() AS DATE);
        DECLARE @mVentaTotal MONEY = 0;

        ;WITH VentaCli AS
        (
            SELECT P.iIdCliente, SUM(P.mTotal) AS mVenta, MAX(P.iIdUsuario) AS iIdUsuarioUltimo
            FROM TAMIA.Pedido P WITH (NOLOCK)
            WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
              AND P.vchEstatusOperativo <> 'CANCELLED'
              AND P.vchTipoVenta IN ('PRESALE','ROUTESALE')
              AND P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
              AND P.iIdCliente > 0
              AND (@iIdRuta = 0 OR P.iIdRuta = @iIdRuta)
              AND (@iIdVendedor = 0 OR P.iIdUsuario = @iIdVendedor)
            GROUP BY P.iIdCliente
        ),
        UltimaCompra AS
        (
            SELECT P.iIdCliente, MAX(P.dtFechaNegocio) AS dtUltimaCompra
            FROM TAMIA.Pedido P WITH (NOLOCK)
            WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
              AND P.vchEstatusOperativo <> 'CANCELLED'
              AND P.vchTipoVenta IN ('PRESALE','ROUTESALE') AND P.iIdCliente > 0
            GROUP BY P.iIdCliente
        ),
        PrimeraCompra AS
        (
            SELECT P.iIdCliente, MIN(P.dtFechaNegocio) AS dtPrimeraCompra
            FROM TAMIA.Pedido P WITH (NOLOCK)
            WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
              AND P.vchEstatusOperativo <> 'CANCELLED'
              AND P.vchTipoVenta IN ('PRESALE','ROUTESALE') AND P.iIdCliente > 0
            GROUP BY P.iIdCliente
        )
        SELECT
            C.iIdCliente,
            C.vchDescripcion AS vchCliente,
            ISNULL(NULLIF(LTRIM(RTRIM(CS.vchGiro)), ''), ISNULL(NULLIF(LTRIM(RTRIM(CC.vchDescripcion)), ''), 'Sin segmento')) AS vchSegmento,
            ISNULL(NULLIF(LTRIM(RTRIM(Z.vchDescripcion)), ''), ISNULL(NULLIF(LTRIM(RTRIM(C.vchCiudad)), ''), 'Sin zona')) AS vchZona,
            ISNULL(U.vchNombre, '') AS vchVendedor,
            ISNULL(VC.mVenta, 0) AS mVentaPeriodo,
            UC.dtUltimaCompra,
            CASE WHEN C.dtAltaUtc > '1900-01-01' THEN CAST(C.dtAltaUtc AS DATE) ELSE PC.dtPrimeraCompra END AS dtAltaNegocio,
            DATEDIFF(DAY, UC.dtUltimaCompra, @dtHoy) AS iDiasSinCompra
        INTO #Base
        FROM TAMIA.Cliente C WITH (NOLOCK)
        LEFT JOIN VentaCli VC ON VC.iIdCliente = C.iIdCliente
        LEFT JOIN UltimaCompra UC ON UC.iIdCliente = C.iIdCliente
        LEFT JOIN PrimeraCompra PC ON PC.iIdCliente = C.iIdCliente
        LEFT JOIN TAMIA.ClienteSegmento CS WITH (NOLOCK) ON CS.iIdCliente = C.iIdCliente
        LEFT JOIN TAMIA.CategoriaCliente CC WITH (NOLOCK) ON CC.iIdCategoriaCliente = C.iIdCategoriaCliente
        LEFT JOIN TAMIA.Zona Z WITH (NOLOCK) ON Z.iIdZona = C.iIdZona
        LEFT JOIN TAMIA.Usuario U WITH (NOLOCK) ON U.iIdUsuario = ISNULL(VC.iIdUsuarioUltimo, 0)
        WHERE C.iIdEmpresa = @iIdEmpresa AND C.bDeleted = 0 AND C.bEnabled = 1;

        SELECT @mVentaTotal = ISNULL(SUM(mVentaPeriodo), 0) FROM #Base WHERE mVentaPeriodo > 0;

        INSERT INTO #Result (vchTipoRegistro, vchClave, vchEtiqueta, iEntero, vchSubtitulo)
        SELECT 'KPI', 'ACTIVOS', 'Clientes con ventas', COUNT(*), 'han comprado al menos 1 vez'
        FROM #Base WHERE mVentaPeriodo > 0;

        INSERT INTO #Result (vchTipoRegistro, vchClave, vchEtiqueta, iEntero, vchSubtitulo)
        SELECT 'KPI', 'NUEVOS', 'Clientes nuevos con venta', COUNT(*), 'alta o 1ª compra en el periodo'
        FROM #Base
        WHERE mVentaPeriodo > 0 AND dtAltaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin;

        INSERT INTO #Result (vchTipoRegistro, vchClave, vchEtiqueta, iEntero, vchSubtitulo)
        SELECT 'KPI', 'RIESGO', 'Clientes en riesgo', COUNT(*), '21–44 días sin compra'
        FROM #Base WHERE iDiasSinCompra BETWEEN 21 AND 44;

        INSERT INTO #Result (vchTipoRegistro, vchClave, vchEtiqueta, iEntero, vchSubtitulo)
        SELECT 'KPI', 'PERDIDOS', 'Clientes sin venta reciente', COUNT(*), '45+ días sin compra'
        FROM #Base WHERE iDiasSinCompra >= 45 OR (mVentaPeriodo = 0 AND dtUltimaCompra IS NOT NULL);

        INSERT INTO #Result (vchTipoRegistro, vchClave, vchEtiqueta, vchSegmento, vchZona, vchVendedor, mValor, dcValor, iIdEntidad, vchSubtitulo)
        SELECT TOP (20) 'PARETO', 'TOP', vchCliente, vchSegmento, vchZona, vchVendedor, mVentaPeriodo,
               CASE WHEN @mVentaTotal = 0 THEN 0 ELSE (mVentaPeriodo / @mVentaTotal) * 100 END,
               iIdCliente, 'participación del periodo'
        FROM #Base WHERE mVentaPeriodo > 0
        ORDER BY mVentaPeriodo DESC;

        INSERT INTO #Result (vchTipoRegistro, vchClave, vchEtiqueta, mValor, dcValor)
        SELECT 'SEGMENTO', 'SEG', vchSegmento, SUM(mVentaPeriodo), 0
        FROM #Base WHERE mVentaPeriodo > 0 GROUP BY vchSegmento;

        INSERT INTO #Result (vchTipoRegistro, vchClave, vchEtiqueta, mValor, dcValor)
        SELECT 'ZONA', 'ZON', vchZona, SUM(mVentaPeriodo), 0
        FROM #Base WHERE mVentaPeriodo > 0 GROUP BY vchZona;

        INSERT INTO #Result (vchTipoRegistro, vchClave, vchEtiqueta, vchVendedor, vchZona, iEntero, iIdEntidad, vchEstado, vchSubtitulo)
        SELECT TOP (50) 'RIESGO', 'REC', vchCliente, vchVendedor, vchZona, ISNULL(iDiasSinCompra, 999), iIdCliente,
               CASE WHEN iDiasSinCompra >= 45 THEN 'Perdido' ELSE 'En riesgo' END,
               CONVERT(VARCHAR(10), dtUltimaCompra, 103)
        FROM #Base
        WHERE (iDiasSinCompra >= 21 OR (mVentaPeriodo = 0 AND dtUltimaCompra IS NOT NULL))
        ORDER BY ISNULL(iDiasSinCompra, 999) DESC;

        INSERT INTO #Result (vchTipoRegistro, vchClave, vchEtiqueta, dcValor, dcValorSecundario, iEntero)
        SELECT 'COHORTE', 'RET', CONVERT(VARCHAR(7), dtAltaNegocio, 126),
               AVG(CASE WHEN DATEDIFF(MONTH, dtAltaNegocio, @dtHoy) >= 1 AND mVentaPeriodo > 0 THEN 1.0 ELSE 0 END) * 100,
               AVG(CASE WHEN DATEDIFF(MONTH, dtAltaNegocio, @dtHoy) >= 3 AND mVentaPeriodo > 0 THEN 1.0 ELSE 0 END) * 100,
               COUNT(*)
        FROM #Base
        WHERE dtAltaNegocio IS NOT NULL
        GROUP BY CONVERT(VARCHAR(7), dtAltaNegocio, 126);

        DROP TABLE #Base;
        IF NOT EXISTS (SELECT 1 FROM #Result)
            INSERT INTO #Result (bResult, vchMessage) VALUES (0, 'Sin datos de clientes para el periodo.');
    END TRY
    BEGIN CATCH
        INSERT INTO #Result (bResult, vchMessage)
        VALUES (0, CONCAT(ERROR_PROCEDURE(), ': ', ERROR_MESSAGE()));
    END CATCH;

    SELECT * FROM #Result;
    DROP TABLE #Result;
END
GO

/* --- Detalle producto / sabor+presentación --- */
IF OBJECT_ID(N'TAMIA.spGetProductoDetalle') IS NULL
    EXEC(N'CREATE PROCEDURE TAMIA.spGetProductoDetalle AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAMIA.spGetProductoDetalle
(
    @iIdEmpresa       INT,
    @dtFechaInicio    DATE,
    @dtFechaFin       DATE,
    @vchSabor         VARCHAR(80) = '',
    @vchPresentacion  VARCHAR(80) = '',
    @iIdRuta          INT = 0,
    @iIdVendedor      INT = 0
)
AS
/*
** Propósito: Drill-down de un sabor/presentación: resumen, serie diaria, pedidos, clientes, rutas.
** Unidades = SUM(dcCantidad). Sin litros.
*/
BEGIN
    SET NOCOUNT ON;
    CREATE TABLE #Result
    (
        bResult             BIT DEFAULT (1),
        vchMessage          VARCHAR(500) DEFAULT (''),
        vchTipoRegistro     VARCHAR(20) DEFAULT (''),
        vchEtiqueta         VARCHAR(200) DEFAULT (''),
        vchSecundario       VARCHAR(200) DEFAULT (''),
        dtFecha             DATE DEFAULT ('1900-01-01'),
        iIdPedido           INT DEFAULT (0),
        iIdCliente          INT DEFAULT (0),
        iIdVendedor         INT DEFAULT (0),
        dcUnidades          DECIMAL(18,4) DEFAULT (0),
        mImporte            MONEY DEFAULT (0),
        dcParticipacionPct  DECIMAL(9,4) DEFAULT (0),
        iEntero             INT DEFAULT (0)
    );

    BEGIN TRY
        DECLARE @sabor VARCHAR(80) = ISNULL(NULLIF(LTRIM(RTRIM(@vchSabor)), ''), 'Sin sabor');
        DECLARE @pres VARCHAR(80) = ISNULL(NULLIF(LTRIM(RTRIM(@vchPresentacion)), ''), 'N/D');

        ;WITH Lineas AS
        (
            SELECT
                P.iIdPedido, P.iIdCliente, P.iIdUsuario, P.iIdRuta, P.dtFechaNegocio, P.mTotal AS mPedido,
                ISNULL(NULLIF(PA.vchSabor, ''), 'Sin sabor') AS vchSabor,
                ISNULL(NULLIF(PA.vchPresentacion, ''), 'N/D') AS vchPresentacion,
                CASE WHEN PD.bDevolucion = 0 THEN PD.dcCantidad ELSE 0 END AS dcUnidades,
                CASE WHEN PD.bDevolucion = 0 THEN PD.mTotal ELSE 0 END AS mImporte,
                ISNULL(C.vchDescripcion, '') AS vchCliente,
                ISNULL(U.vchNombre, '') AS vchVendedor
            FROM TAMIA.Pedido P WITH (NOLOCK)
            INNER JOIN TAMIA.PedidoDetalle PD WITH (NOLOCK) ON PD.iIdPedido = P.iIdPedido
            LEFT JOIN TAMIA.ProductoAtributo PA WITH (NOLOCK) ON PA.iIdProducto = PD.iIdProducto
            LEFT JOIN TAMIA.Cliente C WITH (NOLOCK) ON C.iIdCliente = P.iIdCliente
            LEFT JOIN TAMIA.Usuario U WITH (NOLOCK) ON U.iIdUsuario = P.iIdUsuario
            WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
              AND P.vchTipoVenta IN ('PRESALE','ROUTESALE')
              AND P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
              AND (@iIdRuta = 0 OR P.iIdRuta = @iIdRuta)
              AND (@iIdVendedor = 0 OR P.iIdUsuario = @iIdVendedor)
        )
        SELECT * INTO #L FROM Lineas
        WHERE vchSabor = @sabor AND vchPresentacion = @pres;

        DECLARE @uTot DECIMAL(18,4) = (SELECT ISNULL(SUM(dcUnidades), 0) FROM #L);
        DECLARE @mTot MONEY = (SELECT ISNULL(SUM(mImporte), 0) FROM #L);
        DECLARE @iPed INT = (SELECT COUNT(DISTINCT iIdPedido) FROM #L);
        DECLARE @iCli INT = (SELECT COUNT(DISTINCT iIdCliente) FROM #L WHERE iIdCliente > 0);

        INSERT INTO #Result (vchTipoRegistro, vchEtiqueta, vchSecundario, dcUnidades, mImporte, iEntero)
        VALUES
        ('RESUMEN', @sabor, @pres, @uTot, @mTot, @iPed),
        ('RESUMEN', 'CLIENTES', '', 0, 0, @iCli);

        INSERT INTO #Result (vchTipoRegistro, vchEtiqueta, dtFecha, dcUnidades, mImporte)
        SELECT 'SERIE', CONVERT(VARCHAR(10), dtFechaNegocio, 103), dtFechaNegocio,
               SUM(dcUnidades), SUM(mImporte)
        FROM #L GROUP BY dtFechaNegocio ORDER BY dtFechaNegocio;

        INSERT INTO #Result (vchTipoRegistro, vchEtiqueta, vchSecundario, iIdPedido, iIdCliente, iIdVendedor, dtFecha, dcUnidades, mImporte)
        SELECT TOP (100) 'PEDIDO', vchCliente, vchVendedor, iIdPedido, iIdCliente, iIdUsuario, dtFechaNegocio,
               SUM(dcUnidades), SUM(mImporte)
        FROM #L GROUP BY iIdPedido, iIdCliente, iIdUsuario, dtFechaNegocio, vchCliente, vchVendedor
        ORDER BY dtFechaNegocio DESC, iIdPedido DESC;

        INSERT INTO #Result (vchTipoRegistro, vchEtiqueta, dcUnidades, mImporte, dcParticipacionPct)
        SELECT TOP (20) 'CLIENTE', vchCliente, SUM(dcUnidades), SUM(mImporte),
               CASE WHEN @mTot = 0 THEN 0 ELSE (SUM(mImporte) / @mTot) * 100 END
        FROM #L WHERE iIdCliente > 0
        GROUP BY vchCliente ORDER BY SUM(mImporte) DESC;

        INSERT INTO #Result (vchTipoRegistro, vchEtiqueta, dcUnidades, mImporte)
        SELECT 'RUTA', ISNULL(NULLIF(vchVendedor, ''), 'Sin vendedor'), SUM(dcUnidades), SUM(mImporte)
        FROM #L GROUP BY vchVendedor ORDER BY SUM(mImporte) DESC;

        DROP TABLE #L;
        IF NOT EXISTS (SELECT 1 FROM #Result WHERE vchTipoRegistro <> '')
            INSERT INTO #Result (bResult, vchMessage) VALUES (0, 'Sin ventas para ese sabor/presentación.');
    END TRY
    BEGIN CATCH
        INSERT INTO #Result (bResult, vchMessage) VALUES (0, CONCAT(ERROR_PROCEDURE(), ': ', ERROR_MESSAGE()));
    END CATCH;

    SELECT * FROM #Result;
    DROP TABLE #Result;
END
GO

/* --- Detalle ruta / vendedor --- */
IF OBJECT_ID(N'TAMIA.spGetRutaDetalle') IS NULL
    EXEC(N'CREATE PROCEDURE TAMIA.spGetRutaDetalle AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAMIA.spGetRutaDetalle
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
        bResult             BIT DEFAULT (1),
        vchMessage          VARCHAR(500) DEFAULT (''),
        vchTipoRegistro     VARCHAR(20) DEFAULT (''),
        vchEtiqueta         VARCHAR(200) DEFAULT (''),
        vchSecundario       VARCHAR(200) DEFAULT (''),
        dtFecha             DATE DEFAULT ('1900-01-01'),
        iIdPedido           INT DEFAULT (0),
        iIdCliente          INT DEFAULT (0),
        iIdProducto         INT DEFAULT (0),
        dcUnidades          DECIMAL(18,4) DEFAULT (0),
        mImporte            MONEY DEFAULT (0),
        dcParticipacionPct  DECIMAL(9,4) DEFAULT (0),
        iEntero             INT DEFAULT (0)
    );

    BEGIN TRY
        IF @iIdVendedor = 0 AND @iIdRuta = 0
        BEGIN
            INSERT INTO #Result (bResult, vchMessage) VALUES (0, 'Selecciona una ruta o vendedor.');
            SELECT * FROM #Result; DROP TABLE #Result; RETURN;
        END

        DECLARE @mVenta MONEY = 0, @iPed INT = 0, @iVis INT = 0, @iVisEf INT = 0, @dcU DECIMAL(18,4) = 0;

        SELECT
            @mVenta = ISNULL(SUM(CASE WHEN vchTipoVenta IN ('PRESALE','ROUTESALE') THEN mTotal ELSE 0 END), 0),
            @iPed = ISNULL(SUM(CASE WHEN vchTipoVenta IN ('PRESALE','ROUTESALE') THEN 1 ELSE 0 END), 0)
        FROM TAMIA.Pedido P WITH (NOLOCK)
        WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
          AND P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
          AND (@iIdRuta = 0 OR P.iIdRuta = @iIdRuta)
          AND (@iIdVendedor = 0 OR P.iIdUsuario = @iIdVendedor);

        SELECT @dcU = ISNULL(SUM(CASE WHEN P.vchTipoVenta IN ('PRESALE','ROUTESALE') AND PD.bDevolucion = 0 THEN PD.dcCantidad ELSE 0 END), 0)
        FROM TAMIA.Pedido P WITH (NOLOCK)
        INNER JOIN TAMIA.PedidoDetalle PD WITH (NOLOCK) ON PD.iIdPedido = P.iIdPedido
        WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
          AND P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
          AND (@iIdRuta = 0 OR P.iIdRuta = @iIdRuta)
          AND (@iIdVendedor = 0 OR P.iIdUsuario = @iIdVendedor);

        SELECT @iVis = COUNT(1), @iVisEf = SUM(CASE WHEN RV.bEfectivo = 1 THEN 1 ELSE 0 END)
        FROM TAMIA.Visita V WITH (NOLOCK)
        LEFT JOIN TAMIA.ResultadoVisita RV WITH (NOLOCK) ON RV.iIdResultadoVisita = V.iIdResultadoVisita
        WHERE V.iIdEmpresa = @iIdEmpresa AND V.bDeleted = 0
          AND V.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
          AND (@iIdRuta = 0 OR V.iIdRuta = @iIdRuta)
          AND (@iIdVendedor = 0 OR V.iIdUsuario = @iIdVendedor);

        INSERT INTO #Result (vchTipoRegistro, vchEtiqueta, mImporte, dcUnidades, iEntero, dcParticipacionPct)
        VALUES
        ('RESUMEN', 'VENTA', @mVenta, @dcU, @iPed, CASE WHEN @iVis = 0 THEN 0 ELSE (CAST(@iVisEf AS DECIMAL(18,4)) / @iVis) * 100 END),
        ('RESUMEN', 'VISITAS', 0, 0, @iVis, @iVisEf);

        INSERT INTO #Result (vchTipoRegistro, vchEtiqueta, vchSecundario, iIdProducto, dcUnidades, mImporte, dcParticipacionPct)
        SELECT 'PRODUCTO',
               ISNULL(NULLIF(PA.vchSabor, ''), ISNULL(PR.vchDescripcion, 'Producto')),
               ISNULL(NULLIF(PA.vchPresentacion, ''), 'N/D'),
               PD.iIdProducto,
               SUM(CASE WHEN PD.bDevolucion = 0 THEN PD.dcCantidad ELSE 0 END),
               SUM(CASE WHEN PD.bDevolucion = 0 THEN PD.mTotal ELSE 0 END),
               CASE WHEN @mVenta = 0 THEN 0 ELSE (SUM(CASE WHEN PD.bDevolucion = 0 THEN PD.mTotal ELSE 0 END) / @mVenta) * 100 END
        FROM TAMIA.Pedido P WITH (NOLOCK)
        INNER JOIN TAMIA.PedidoDetalle PD WITH (NOLOCK) ON PD.iIdPedido = P.iIdPedido
        LEFT JOIN TAMIA.Producto PR WITH (NOLOCK) ON PR.iIdProducto = PD.iIdProducto
        LEFT JOIN TAMIA.ProductoAtributo PA WITH (NOLOCK) ON PA.iIdProducto = PD.iIdProducto
        WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
          AND P.vchTipoVenta IN ('PRESALE','ROUTESALE')
          AND P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
          AND (@iIdRuta = 0 OR P.iIdRuta = @iIdRuta)
          AND (@iIdVendedor = 0 OR P.iIdUsuario = @iIdVendedor)
        GROUP BY PD.iIdProducto, PA.vchSabor, PA.vchPresentacion, PR.vchDescripcion;

        INSERT INTO #Result (vchTipoRegistro, vchEtiqueta, vchSecundario, iIdPedido, iIdCliente, dtFecha, mImporte, dcUnidades)
        SELECT TOP (150) 'PEDIDO', ISNULL(C.vchDescripcion, 'Cliente'), ISNULL(C.vchCodigo, ''),
               P.iIdPedido, P.iIdCliente, P.dtFechaNegocio, P.mTotal,
               (SELECT ISNULL(SUM(PD.dcCantidad), 0) FROM TAMIA.PedidoDetalle PD WHERE PD.iIdPedido = P.iIdPedido AND PD.bDevolucion = 0)
        FROM TAMIA.Pedido P WITH (NOLOCK)
        LEFT JOIN TAMIA.Cliente C WITH (NOLOCK) ON C.iIdCliente = P.iIdCliente
        WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
          AND P.vchTipoVenta IN ('PRESALE','ROUTESALE')
          AND P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
          AND (@iIdRuta = 0 OR P.iIdRuta = @iIdRuta)
          AND (@iIdVendedor = 0 OR P.iIdUsuario = @iIdVendedor)
        ORDER BY P.dtFechaNegocio DESC, P.iIdPedido DESC;

        INSERT INTO #Result (vchTipoRegistro, vchEtiqueta, iEntero, dcParticipacionPct)
        SELECT 'MOTIVO', ISNULL(NULLIF(RV.vchDescripcion, ''), 'Sin motivo'), COUNT(1),
               CASE WHEN @iVis = 0 THEN 0 ELSE (CAST(COUNT(1) AS DECIMAL(18,4)) / @iVis) * 100 END
        FROM TAMIA.Visita V WITH (NOLOCK)
        LEFT JOIN TAMIA.ResultadoVisita RV WITH (NOLOCK) ON RV.iIdResultadoVisita = V.iIdResultadoVisita
        WHERE V.iIdEmpresa = @iIdEmpresa AND V.bDeleted = 0
          AND V.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
          AND (@iIdRuta = 0 OR V.iIdRuta = @iIdRuta)
          AND (@iIdVendedor = 0 OR V.iIdUsuario = @iIdVendedor)
          AND ISNULL(RV.bEfectivo, 0) = 0
        GROUP BY RV.vchDescripcion;
    END TRY
    BEGIN CATCH
        INSERT INTO #Result (bResult, vchMessage) VALUES (0, CONCAT(ERROR_PROCEDURE(), ': ', ERROR_MESSAGE()));
    END CATCH;

    SELECT * FROM #Result;
    DROP TABLE #Result;
END
GO

/* --- Ticket de pedido --- */
IF OBJECT_ID(N'TAMIA.spGetPedidoTicket') IS NULL
    EXEC(N'CREATE PROCEDURE TAMIA.spGetPedidoTicket AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAMIA.spGetPedidoTicket
(
    @iIdEmpresa INT,
    @iIdPedido  INT
)
AS
BEGIN
    SET NOCOUNT ON;
    CREATE TABLE #Result
    (
        bResult         BIT DEFAULT (1),
        vchMessage      VARCHAR(500) DEFAULT (''),
        vchTipoRegistro VARCHAR(20) DEFAULT (''),
        vchEtiqueta     VARCHAR(200) DEFAULT (''),
        vchSecundario   VARCHAR(200) DEFAULT (''),
        dtFecha         DATE DEFAULT ('1900-01-01'),
        iIdPedido       INT DEFAULT (0),
        iIdCliente      INT DEFAULT (0),
        iIdProducto     INT DEFAULT (0),
        dcUnidades      DECIMAL(18,4) DEFAULT (0),
        mPrecio         MONEY DEFAULT (0),
        mImporte        MONEY DEFAULT (0)
    );

    BEGIN TRY
        INSERT INTO #Result (vchTipoRegistro, vchEtiqueta, vchSecundario, iIdPedido, iIdCliente, dtFecha, mImporte)
        SELECT 'CABECERA', ISNULL(C.vchDescripcion, ''), ISNULL(U.vchNombre, ''),
               P.iIdPedido, P.iIdCliente, P.dtFechaNegocio, P.mTotal
        FROM TAMIA.Pedido P WITH (NOLOCK)
        LEFT JOIN TAMIA.Cliente C WITH (NOLOCK) ON C.iIdCliente = P.iIdCliente
        LEFT JOIN TAMIA.Usuario U WITH (NOLOCK) ON U.iIdUsuario = P.iIdUsuario
        WHERE P.iIdEmpresa = @iIdEmpresa AND P.iIdPedido = @iIdPedido AND P.bDeleted = 0;

        INSERT INTO #Result (vchTipoRegistro, vchEtiqueta, vchSecundario, iIdPedido, iIdProducto, dcUnidades, mPrecio, mImporte)
        SELECT 'LINEA',
               ISNULL(NULLIF(PA.vchSabor, ''), ISNULL(PR.vchDescripcion, 'Producto')),
               ISNULL(NULLIF(PA.vchPresentacion, ''), ISNULL(PR.vchCodigo, '')),
               PD.iIdPedido, PD.iIdProducto, PD.dcCantidad, PD.mPrecio, PD.mTotal
        FROM TAMIA.PedidoDetalle PD WITH (NOLOCK)
        INNER JOIN TAMIA.Pedido P WITH (NOLOCK) ON P.iIdPedido = PD.iIdPedido
        LEFT JOIN TAMIA.Producto PR WITH (NOLOCK) ON PR.iIdProducto = PD.iIdProducto
        LEFT JOIN TAMIA.ProductoAtributo PA WITH (NOLOCK) ON PA.iIdProducto = PD.iIdProducto
        WHERE P.iIdEmpresa = @iIdEmpresa AND PD.iIdPedido = @iIdPedido
        ORDER BY PD.iIdPedidoDetalle;

        IF NOT EXISTS (SELECT 1 FROM #Result)
            INSERT INTO #Result (bResult, vchMessage) VALUES (0, 'Pedido no encontrado.');
    END TRY
    BEGIN CATCH
        INSERT INTO #Result (bResult, vchMessage) VALUES (0, CONCAT(ERROR_PROCEDURE(), ': ', ERROR_MESSAGE()));
    END CATCH;

    SELECT * FROM #Result;
    DROP TABLE #Result;
END
GO

/* --- Detalle cliente --- */
IF OBJECT_ID(N'TAMIA.spGetClienteDetalle') IS NULL
    EXEC(N'CREATE PROCEDURE TAMIA.spGetClienteDetalle AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAMIA.spGetClienteDetalle
(
    @iIdEmpresa     INT,
    @dtFechaInicio  DATE,
    @dtFechaFin     DATE,
    @iIdCliente     INT,
    @vchAgrupacion  VARCHAR(20) = 'DIA' -- DIA | SEMANA | MES | ANIO
)
AS
BEGIN
    SET NOCOUNT ON;
    CREATE TABLE #Result
    (
        bResult             BIT DEFAULT (1),
        vchMessage          VARCHAR(500) DEFAULT (''),
        vchTipoRegistro     VARCHAR(20) DEFAULT (''),
        vchEtiqueta         VARCHAR(200) DEFAULT (''),
        vchSecundario       VARCHAR(200) DEFAULT (''),
        dtFecha             DATE DEFAULT ('1900-01-01'),
        iIdPedido           INT DEFAULT (0),
        iIdProducto         INT DEFAULT (0),
        dcUnidades          DECIMAL(18,4) DEFAULT (0),
        mImporte            MONEY DEFAULT (0),
        dcPromedio          DECIMAL(18,4) DEFAULT (0),
        iEntero             INT DEFAULT (0)
    );

    BEGIN TRY
        IF ISNULL(@iIdCliente, 0) <= 0
        BEGIN
            INSERT INTO #Result (bResult, vchMessage) VALUES (0, 'Cliente inválido.');
            SELECT * FROM #Result; DROP TABLE #Result; RETURN;
        END

        DECLARE @mTot MONEY = 0, @iPed INT = 0, @dcU DECIMAL(18,4) = 0;

        SELECT @mTot = ISNULL(SUM(mTotal), 0), @iPed = COUNT(1)
        FROM TAMIA.Pedido P WITH (NOLOCK)
        WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0 AND P.iIdCliente = @iIdCliente
          AND P.vchTipoVenta IN ('PRESALE','ROUTESALE')
          AND P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin;

        SELECT @dcU = ISNULL(SUM(CASE WHEN PD.bDevolucion = 0 THEN PD.dcCantidad ELSE 0 END), 0)
        FROM TAMIA.Pedido P WITH (NOLOCK)
        INNER JOIN TAMIA.PedidoDetalle PD WITH (NOLOCK) ON PD.iIdPedido = P.iIdPedido
        WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0 AND P.iIdCliente = @iIdCliente
          AND P.vchTipoVenta IN ('PRESALE','ROUTESALE')
          AND P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin;

        INSERT INTO #Result (vchTipoRegistro, vchEtiqueta, mImporte, dcUnidades, iEntero, dcPromedio)
        SELECT 'RESUMEN', ISNULL(C.vchDescripcion, 'Cliente'), @mTot, @dcU, @iPed,
               CASE WHEN @iPed = 0 THEN 0 ELSE @mTot / @iPed END
        FROM TAMIA.Cliente C WITH (NOLOCK) WHERE C.iIdCliente = @iIdCliente;

        -- Serie / promedio por agrupación
        IF UPPER(@vchAgrupacion) = 'MES'
            INSERT INTO #Result (vchTipoRegistro, vchEtiqueta, dtFecha, mImporte, dcUnidades, iEntero, dcPromedio)
            SELECT 'SERIE', CONVERT(VARCHAR(7), P.dtFechaNegocio, 126), MIN(P.dtFechaNegocio),
                   SUM(P.mTotal), 0, COUNT(1), AVG(P.mTotal)
            FROM TAMIA.Pedido P WITH (NOLOCK)
            WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0 AND P.iIdCliente = @iIdCliente
              AND P.vchTipoVenta IN ('PRESALE','ROUTESALE')
              AND P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
            GROUP BY CONVERT(VARCHAR(7), P.dtFechaNegocio, 126);
        ELSE IF UPPER(@vchAgrupacion) = 'ANIO'
            INSERT INTO #Result (vchTipoRegistro, vchEtiqueta, dtFecha, mImporte, dcUnidades, iEntero, dcPromedio)
            SELECT 'SERIE', CAST(YEAR(P.dtFechaNegocio) AS VARCHAR(4)), MIN(P.dtFechaNegocio),
                   SUM(P.mTotal), 0, COUNT(1), AVG(P.mTotal)
            FROM TAMIA.Pedido P WITH (NOLOCK)
            WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0 AND P.iIdCliente = @iIdCliente
              AND P.vchTipoVenta IN ('PRESALE','ROUTESALE')
              AND P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
            GROUP BY YEAR(P.dtFechaNegocio);
        ELSE IF UPPER(@vchAgrupacion) = 'SEMANA'
            INSERT INTO #Result (vchTipoRegistro, vchEtiqueta, dtFecha, mImporte, dcUnidades, iEntero, dcPromedio)
            SELECT 'SERIE', CONCAT('S', DATEPART(ISO_WEEK, P.dtFechaNegocio), '-', YEAR(P.dtFechaNegocio)),
                   MIN(P.dtFechaNegocio), SUM(P.mTotal), 0, COUNT(1), AVG(P.mTotal)
            FROM TAMIA.Pedido P WITH (NOLOCK)
            WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0 AND P.iIdCliente = @iIdCliente
              AND P.vchTipoVenta IN ('PRESALE','ROUTESALE')
              AND P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
            GROUP BY YEAR(P.dtFechaNegocio), DATEPART(ISO_WEEK, P.dtFechaNegocio);
        ELSE
            INSERT INTO #Result (vchTipoRegistro, vchEtiqueta, dtFecha, mImporte, dcUnidades, iEntero, dcPromedio)
            SELECT 'SERIE', CONVERT(VARCHAR(10), P.dtFechaNegocio, 103), P.dtFechaNegocio,
                   SUM(P.mTotal), 0, COUNT(1), AVG(P.mTotal)
            FROM TAMIA.Pedido P WITH (NOLOCK)
            WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0 AND P.iIdCliente = @iIdCliente
              AND P.vchTipoVenta IN ('PRESALE','ROUTESALE')
              AND P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
            GROUP BY P.dtFechaNegocio;

        INSERT INTO #Result (vchTipoRegistro, vchEtiqueta, vchSecundario, iIdPedido, dtFecha, mImporte, dcUnidades)
        SELECT TOP (100) 'PEDIDO', CONVERT(VARCHAR(10), P.dtFechaNegocio, 103), ISNULL(U.vchNombre, ''),
               P.iIdPedido, P.dtFechaNegocio, P.mTotal,
               (SELECT ISNULL(SUM(PD.dcCantidad), 0) FROM TAMIA.PedidoDetalle PD WHERE PD.iIdPedido = P.iIdPedido AND PD.bDevolucion = 0)
        FROM TAMIA.Pedido P WITH (NOLOCK)
        LEFT JOIN TAMIA.Usuario U WITH (NOLOCK) ON U.iIdUsuario = P.iIdUsuario
        WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0 AND P.iIdCliente = @iIdCliente
          AND P.vchTipoVenta IN ('PRESALE','ROUTESALE')
          AND P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
        ORDER BY P.dtFechaNegocio DESC;

        INSERT INTO #Result (vchTipoRegistro, vchEtiqueta, vchSecundario, iIdPedido, iIdProducto, dcUnidades, mImporte)
        SELECT 'LINEA',
               ISNULL(NULLIF(PA.vchSabor, ''), ISNULL(PR.vchDescripcion, 'Producto')),
               ISNULL(NULLIF(PA.vchPresentacion, ''), ''),
               PD.iIdPedido, PD.iIdProducto, PD.dcCantidad, PD.mTotal
        FROM TAMIA.PedidoDetalle PD WITH (NOLOCK)
        INNER JOIN TAMIA.Pedido P WITH (NOLOCK) ON P.iIdPedido = PD.iIdPedido
        LEFT JOIN TAMIA.Producto PR WITH (NOLOCK) ON PR.iIdProducto = PD.iIdProducto
        LEFT JOIN TAMIA.ProductoAtributo PA WITH (NOLOCK) ON PA.iIdProducto = PD.iIdProducto
        WHERE P.iIdEmpresa = @iIdEmpresa AND P.iIdCliente = @iIdCliente AND P.bDeleted = 0
          AND P.vchTipoVenta IN ('PRESALE','ROUTESALE')
          AND P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
          AND PD.bDevolucion = 0;
    END TRY
    BEGIN CATCH
        INSERT INTO #Result (bResult, vchMessage) VALUES (0, CONCAT(ERROR_PROCEDURE(), ': ', ERROR_MESSAGE()));
    END CATCH;

    SELECT * FROM #Result;
    DROP TABLE #Result;
END
GO
