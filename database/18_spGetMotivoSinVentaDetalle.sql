/* ============================================================================
  Detalle de clientes por motivo sin venta (visitas no efectivas).
  Ejecutar en Engrama / schema TAMIA.
============================================================================ */
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'TAMIA.spGetMotivoSinVentaDetalle') IS NULL
    EXEC(N'CREATE PROCEDURE TAMIA.spGetMotivoSinVentaDetalle AS SET NOCOUNT ON;');
GO

/*
** Propósito: Desglose de clientes/visitas para un motivo del ranking
**            «Motivos sin venta» (ResultadoVisita.bEfectivo = 0).
*/
ALTER PROCEDURE TAMIA.spGetMotivoSinVentaDetalle
(
    @iIdEmpresa     INT,
    @dtFechaInicio  DATE,
    @dtFechaFin     DATE,
    @vchMotivo      VARCHAR(120),
    @iIdRuta        INT = 0,
    @iIdVendedor    INT = 0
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
        iIdVendedor     INT DEFAULT (0),
        iIdProducto     INT DEFAULT (0),
        dcUnidades      DECIMAL(18,4) DEFAULT (0),
        mImporte        MONEY DEFAULT (0),
        mPrecio         MONEY DEFAULT (0),
        dcParticipacionPct DECIMAL(9,4) DEFAULT (0),
        dcPromedio      DECIMAL(18,4) DEFAULT (0),
        iEntero         INT DEFAULT (0)
    );

    BEGIN TRY
        DECLARE @motivo VARCHAR(120) = ISNULL(NULLIF(LTRIM(RTRIM(@vchMotivo)), ''), 'Sin resultado');

        ;WITH Vis AS
        (
            SELECT
                V.iIdVisita,
                V.iIdCliente,
                V.iIdUsuario,
                V.dtFechaNegocio,
                ISNULL(NULLIF(RV.vchDescripcion, ''), 'Sin resultado') AS vchMotivo,
                ISNULL(C.vchDescripcion, CASE WHEN V.iIdCliente > 0 THEN CONCAT('Cliente #', V.iIdCliente) ELSE 'Sin cliente' END) AS vchCliente,
                ISNULL(U.vchNombre, 'Sin vendedor') AS vchVendedor
            FROM TAMIA.Visita V WITH (NOLOCK)
            LEFT JOIN TAMIA.ResultadoVisita RV WITH (NOLOCK) ON RV.iIdResultadoVisita = V.iIdResultadoVisita
            LEFT JOIN TAMIA.Cliente C WITH (NOLOCK) ON C.iIdCliente = V.iIdCliente
            LEFT JOIN TAMIA.Usuario U WITH (NOLOCK) ON U.iIdUsuario = V.iIdUsuario
            WHERE V.iIdEmpresa = @iIdEmpresa AND V.bDeleted = 0
              AND V.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
              AND (@iIdRuta = 0 OR V.iIdRuta = @iIdRuta)
              AND (@iIdVendedor = 0 OR V.iIdUsuario = @iIdVendedor)
              AND ISNULL(RV.bEfectivo, 0) = 0
        )
        SELECT * INTO #Vis FROM Vis WHERE vchMotivo = @motivo;

        DECLARE @iVis INT = (SELECT COUNT(1) FROM #Vis);
        DECLARE @iCli INT = (SELECT COUNT(DISTINCT iIdCliente) FROM #Vis WHERE iIdCliente > 0);

        INSERT INTO #Result (vchTipoRegistro, vchEtiqueta, vchSecundario, iEntero, dcParticipacionPct)
        VALUES ('RESUMEN', @motivo, 'visitas no efectivas', @iVis, @iCli);

        -- Una fila por cliente: visitas del motivo + última fecha + vendedor más reciente
        INSERT INTO #Result (vchTipoRegistro, vchEtiqueta, vchSecundario, iIdCliente, iIdVendedor, dtFecha, iEntero)
        SELECT TOP (200)
            'CLIENTE',
            MAX(vchCliente),
            MAX(vchVendedor),
            iIdCliente,
            MAX(iIdUsuario),
            MAX(dtFechaNegocio),
            COUNT(1)
        FROM #Vis
        GROUP BY iIdCliente
        ORDER BY COUNT(1) DESC, MAX(dtFechaNegocio) DESC;

        -- Detalle visita a visita (útil si quieren ver fechas)
        INSERT INTO #Result (vchTipoRegistro, vchEtiqueta, vchSecundario, iIdCliente, iIdVendedor, dtFecha, iEntero)
        SELECT TOP (300)
            'VISITA',
            vchCliente,
            vchVendedor,
            iIdCliente,
            iIdUsuario,
            dtFechaNegocio,
            iIdVisita
        FROM #Vis
        ORDER BY dtFechaNegocio DESC, iIdVisita DESC;

        DROP TABLE #Vis;

        IF @iVis = 0
            INSERT INTO #Result (bResult, vchMessage) VALUES (0, 'Sin visitas para ese motivo en el periodo.');
    END TRY
    BEGIN CATCH
        INSERT INTO #Result (bResult, vchMessage)
        VALUES (0, CONCAT(ERROR_PROCEDURE(), ': ', ERROR_MESSAGE()));
    END CATCH;

    SELECT * FROM #Result;
    DROP TABLE #Result;
END
GO
