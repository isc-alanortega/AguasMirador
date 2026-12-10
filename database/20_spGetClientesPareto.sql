/* ============================================================================
  Pareto paginado de clientes por venta (20 en 20) + búsqueda por nombre.
  Ejecutar en Engrama / schema TAMIA.
============================================================================ */
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'TAMIA.spGetClientesPareto') IS NULL
    EXEC(N'CREATE PROCEDURE TAMIA.spGetClientesPareto AS SET NOCOUNT ON;');
GO

/*
** Propósito: Página de clientes ordenados por venta del periodo (mismo ranking que Pareto).
** @iOffset 0-based; @iPageSize default 20.
** @vchBusqueda: si tiene texto, filtra por nombre (LIKE); RESUMEN.iEntero = total filtrado.
** RESUMEN.iEntero = total clientes con venta > 0 (o coincidencias); PARETO = filas de la página.
*/
ALTER PROCEDURE TAMIA.spGetClientesPareto
(
    @iIdEmpresa     INT,
    @dtFechaInicio  DATE,
    @dtFechaFin     DATE,
    @iIdRuta        INT = 0,
    @iIdVendedor    INT = 0,
    @iOffset        INT = 0,
    @iPageSize      INT = 20,
    @vchBusqueda    VARCHAR(120) = NULL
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
        iIdEntidad          INT DEFAULT (0),
        vchEstado           VARCHAR(20) DEFAULT (''),
        vchSubtitulo        VARCHAR(200) DEFAULT ('')
    );

    BEGIN TRY
        IF ISNULL(@iOffset, 0) < 0 SET @iOffset = 0;
        IF ISNULL(@iPageSize, 0) <= 0 SET @iPageSize = 20;
        IF @iPageSize > 100 SET @iPageSize = 100;

        DECLARE @busq VARCHAR(120) = NULLIF(LTRIM(RTRIM(@vchBusqueda)), '');
        DECLARE @mVentaTotal MONEY = 0;
        DECLARE @iTotal INT = 0;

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
            HAVING SUM(P.mTotal) > 0
        )
        SELECT
            C.iIdCliente,
            C.vchDescripcion AS vchCliente,
            ISNULL(NULLIF(LTRIM(RTRIM(CS.vchGiro)), ''), ISNULL(NULLIF(LTRIM(RTRIM(CC.vchDescripcion)), ''), 'Sin segmento')) AS vchSegmento,
            ISNULL(NULLIF(LTRIM(RTRIM(Z.vchDescripcion)), ''), ISNULL(NULLIF(LTRIM(RTRIM(C.vchCiudad)), ''), 'Sin zona')) AS vchZona,
            ISNULL(U.vchNombre, '') AS vchVendedor,
            VC.mVenta AS mVentaPeriodo
        INTO #Rank
        FROM VentaCli VC
        INNER JOIN TAMIA.Cliente C WITH (NOLOCK) ON C.iIdCliente = VC.iIdCliente
        LEFT JOIN TAMIA.ClienteSegmento CS WITH (NOLOCK) ON CS.iIdCliente = C.iIdCliente
        LEFT JOIN TAMIA.CategoriaCliente CC WITH (NOLOCK) ON CC.iIdCategoriaCliente = C.iIdCategoriaCliente
        LEFT JOIN TAMIA.Zona Z WITH (NOLOCK) ON Z.iIdZona = C.iIdZona
        LEFT JOIN TAMIA.Usuario U WITH (NOLOCK) ON U.iIdUsuario = VC.iIdUsuarioUltimo
        WHERE C.iIdEmpresa = @iIdEmpresa AND C.bDeleted = 0 AND C.bEnabled = 1
          AND (@busq IS NULL OR C.vchDescripcion LIKE '%' + @busq + '%');

        -- % de participación siempre vs venta total del periodo (sin filtro de nombre).
        SELECT @mVentaTotal = ISNULL(SUM(P.mTotal), 0)
        FROM TAMIA.Pedido P WITH (NOLOCK)
        WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
          AND P.vchEstatusOperativo <> 'CANCELLED'
          AND P.vchTipoVenta IN ('PRESALE','ROUTESALE')
          AND P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
          AND P.iIdCliente > 0
          AND (@iIdRuta = 0 OR P.iIdRuta = @iIdRuta)
          AND (@iIdVendedor = 0 OR P.iIdUsuario = @iIdVendedor);

        SELECT @iTotal = COUNT(1) FROM #Rank;

        INSERT INTO #Result (vchTipoRegistro, vchClave, vchEtiqueta, iEntero, mValor, vchSubtitulo)
        VALUES (
            'RESUMEN', 'TOTAL',
            CASE WHEN @busq IS NULL THEN 'Clientes con venta' ELSE 'Coincidencias de búsqueda' END,
            @iTotal, @mVentaTotal,
            CONCAT('offset ', @iOffset, ' size ', @iPageSize, CASE WHEN @busq IS NULL THEN '' ELSE CONCAT(' busq=', @busq) END)
        );

        INSERT INTO #Result (vchTipoRegistro, vchClave, vchEtiqueta, vchSegmento, vchZona, vchVendedor, mValor, dcValor, iIdEntidad, vchSubtitulo)
        SELECT
            'PARETO', 'TOP', vchCliente, vchSegmento, vchZona, vchVendedor, mVentaPeriodo,
            CASE WHEN @mVentaTotal = 0 THEN 0 ELSE (mVentaPeriodo / @mVentaTotal) * 100 END,
            iIdCliente,
            'participación del periodo'
        FROM #Rank
        ORDER BY mVentaPeriodo DESC, iIdCliente
        OFFSET @iOffset ROWS FETCH NEXT @iPageSize ROWS ONLY;

        DROP TABLE #Rank;

        -- Sin filtro: vacío del periodo es “no data”. Con búsqueda: vacío = 0 coincidencias (sigue OK).
        IF @iTotal = 0 AND @busq IS NULL
            INSERT INTO #Result (bResult, vchMessage) VALUES (0, 'Sin clientes con venta en el periodo.');
    END TRY
    BEGIN CATCH
        INSERT INTO #Result (bResult, vchMessage)
        VALUES (0, CONCAT(ERROR_PROCEDURE(), ': ', ERROR_MESSAGE()));
    END CATCH;

    SELECT * FROM #Result;
    DROP TABLE #Result;
END
GO
