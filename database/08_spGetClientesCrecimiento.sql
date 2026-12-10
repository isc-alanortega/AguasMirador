/* ============================================================================
   TAMIA.spGetClientesCrecimiento — Tab 4 Clientes y Crecimiento
   KPI / PARETO / SEGMENTO / ZONA / RIESGO / COHORTE desde Cliente + Pedido.
   Ejecutar en catálogo Engrama (esquema TAMIA).
============================================================================ */
SET NOCOUNT ON;
GO

IF OBJECT_ID(N'TAMIA.spGetClientesCrecimiento') IS NULL
    EXEC(N'CREATE PROCEDURE TAMIA.spGetClientesCrecimiento AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAMIA.spGetClientesCrecimiento
(
    @iIdEmpresa     INT,
    @dtFechaInicio  DATE,
    @dtFechaFin     DATE,
    @iIdRuta        INT = 0,
    @iIdVendedor    INT = 0
)
AS
/*
** Nombre:       TAMIA.spGetClientesCrecimiento
** Propósito:    Pareto, riesgo, segmentos/zonas y cohortes con datos reales Handy.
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
        vchEtiqueta         VARCHAR(200) DEFAULT (''),
        vchSegmento         VARCHAR(120) DEFAULT (''),
        vchZona             VARCHAR(120) DEFAULT (''),
        vchVendedor         VARCHAR(150) DEFAULT (''),
        mValor              MONEY DEFAULT (0),
        dcValor             DECIMAL(18,4) DEFAULT (0),
        dcValorSecundario   DECIMAL(18,4) DEFAULT (0),
        iEntero             INT DEFAULT (0),
        vchEstado           VARCHAR(20) DEFAULT (''),
        vchSubtitulo        VARCHAR(200) DEFAULT ('')
    );

    BEGIN TRY
        DECLARE @dtHoy DATE = CAST(SYSUTCDATETIME() AS DATE);
        DECLARE @mVentaTotal MONEY = 0;

        ;WITH VentaCli AS
        (
            SELECT
                P.iIdCliente,
                SUM(P.mTotal) AS mVenta,
                MAX(P.iIdUsuario) AS iIdUsuarioUltimo
            FROM TAMIA.Pedido P WITH (NOLOCK)
            WHERE P.iIdEmpresa = @iIdEmpresa
              AND P.bDeleted = 0
              AND P.vchEstatusOperativo <> 'CANCELLED'
              AND P.vchTipoVenta IN ('PRESALE', 'ROUTESALE')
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
            WHERE P.iIdEmpresa = @iIdEmpresa
              AND P.bDeleted = 0
              AND P.vchEstatusOperativo <> 'CANCELLED'
              AND P.vchTipoVenta IN ('PRESALE', 'ROUTESALE')
              AND P.iIdCliente > 0
            GROUP BY P.iIdCliente
        ),
        PrimeraCompra AS
        (
            SELECT P.iIdCliente, MIN(P.dtFechaNegocio) AS dtPrimeraCompra
            FROM TAMIA.Pedido P WITH (NOLOCK)
            WHERE P.iIdEmpresa = @iIdEmpresa
              AND P.bDeleted = 0
              AND P.vchEstatusOperativo <> 'CANCELLED'
              AND P.vchTipoVenta IN ('PRESALE', 'ROUTESALE')
              AND P.iIdCliente > 0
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
            CASE
                WHEN C.dtAltaUtc > '1900-01-01' THEN CAST(C.dtAltaUtc AS DATE)
                ELSE PC.dtPrimeraCompra
            END AS dtAltaEfectiva,
            DATEDIFF(DAY, UC.dtUltimaCompra, @dtHoy) AS iDiasSinCompra
        INTO #Base
        FROM TAMIA.Cliente C WITH (NOLOCK)
        LEFT JOIN VentaCli VC ON VC.iIdCliente = C.iIdCliente
        LEFT JOIN UltimaCompra UC ON UC.iIdCliente = C.iIdCliente
        LEFT JOIN PrimeraCompra PC ON PC.iIdCliente = C.iIdCliente
        LEFT JOIN TAMIA.ClienteSegmento CS WITH (NOLOCK) ON CS.iIdCliente = C.iIdCliente
        LEFT JOIN TAMIA.CategoriaCliente CC WITH (NOLOCK) ON CC.iIdCategoriaCliente = C.iIdCategoriaCliente
        LEFT JOIN TAMIA.Zona Z WITH (NOLOCK) ON Z.iIdZona = C.iIdZona
        LEFT JOIN TAMIA.Usuario U WITH (NOLOCK) ON U.iIdUsuario = VC.iIdUsuarioUltimo
        WHERE C.iIdEmpresa = @iIdEmpresa
          AND C.bDeleted = 0
          AND C.bEnabled = 1;

        SELECT @mVentaTotal = ISNULL(SUM(mVentaPeriodo), 0) FROM #Base WHERE mVentaPeriodo > 0;

        DECLARE @iActivos INT = (SELECT COUNT(1) FROM #Base WHERE mVentaPeriodo > 0);
        DECLARE @iNuevos INT = (SELECT COUNT(1) FROM #Base WHERE dtAltaEfectiva BETWEEN @dtFechaInicio AND @dtFechaFin);
        DECLARE @iRiesgo INT = (SELECT COUNT(1) FROM #Base WHERE dtUltimaCompra IS NOT NULL AND iDiasSinCompra BETWEEN 21 AND 44);
        DECLARE @iPerdidos INT = (SELECT COUNT(1) FROM #Base WHERE dtUltimaCompra IS NOT NULL AND iDiasSinCompra >= 45);
        DECLARE @iCatalogo INT = (SELECT COUNT(1) FROM #Base);

        INSERT INTO #Result (vchTipoRegistro, vchClave, vchEtiqueta, iEntero, vchSubtitulo)
        VALUES
        ('KPI', 'ACTIVOS', 'Clientes activos', @iActivos, CONCAT(@iActivos, ' con compra · catálogo ', @iCatalogo)),
        ('KPI', 'NUEVOS', 'Clientes nuevos', @iNuevos, 'Alta o primera compra en el periodo'),
        ('KPI', 'RIESGO', 'En riesgo', @iRiesgo, '21–44 días sin compra'),
        ('KPI', 'PERDIDOS', 'Perdidos', @iPerdidos, '45+ días sin compra');

        INSERT INTO #Result (vchTipoRegistro, vchClave, vchEtiqueta, vchSegmento, vchZona, vchVendedor, mValor, dcValor, iEntero, vchEstado)
        SELECT TOP (20)
            'PARETO', 'CLIENTE', B.vchCliente, B.vchSegmento, B.vchZona, B.vchVendedor,
            B.mVentaPeriodo,
            CASE WHEN @mVentaTotal = 0 THEN 0 ELSE (B.mVentaPeriodo / @mVentaTotal) * 100.0 END,
            ISNULL(B.iDiasSinCompra, 0),
            'Activo'
        FROM #Base B
        WHERE B.mVentaPeriodo > 0
        ORDER BY B.mVentaPeriodo DESC;

        INSERT INTO #Result (vchTipoRegistro, vchClave, vchEtiqueta, mValor, dcValor)
        SELECT 'SEGMENTO', 'SEGMENTO', B.vchSegmento, SUM(B.mVentaPeriodo),
               CASE WHEN @mVentaTotal = 0 THEN 0 ELSE (SUM(B.mVentaPeriodo) / @mVentaTotal) * 100.0 END
        FROM #Base B
        WHERE B.mVentaPeriodo > 0
        GROUP BY B.vchSegmento;

        INSERT INTO #Result (vchTipoRegistro, vchClave, vchEtiqueta, mValor, dcValor)
        SELECT 'ZONA', 'ZONA', B.vchZona, SUM(B.mVentaPeriodo),
               CASE WHEN @mVentaTotal = 0 THEN 0 ELSE (SUM(B.mVentaPeriodo) / @mVentaTotal) * 100.0 END
        FROM #Base B
        WHERE B.mVentaPeriodo > 0
        GROUP BY B.vchZona;

        INSERT INTO #Result (vchTipoRegistro, vchClave, vchEtiqueta, vchSegmento, vchZona, vchVendedor, iEntero, vchEstado)
        SELECT TOP (50)
            'RIESGO', 'CLIENTE', B.vchCliente, B.vchSegmento, B.vchZona, B.vchVendedor,
            B.iDiasSinCompra,
            CASE WHEN B.iDiasSinCompra >= 45 THEN 'Perdido' ELSE 'EnRiesgo' END
        FROM #Base B
        WHERE B.dtUltimaCompra IS NOT NULL
          AND B.iDiasSinCompra >= 21
        ORDER BY B.iDiasSinCompra DESC;

        ;WITH Coh AS
        (
            SELECT
                DATEFROMPARTS(YEAR(B.dtAltaEfectiva), MONTH(B.dtAltaEfectiva), 1) AS dtMesAlta,
                B.iIdCliente,
                B.dtAltaEfectiva
            FROM #Base B
            WHERE B.dtAltaEfectiva IS NOT NULL
              AND B.dtAltaEfectiva >= DATEADD(MONTH, -6, DATEFROMPARTS(YEAR(@dtHoy), MONTH(@dtHoy), 1))
        ),
        Activos AS
        (
            SELECT
                C.dtMesAlta,
                CASE WHEN EXISTS (
                    SELECT 1 FROM TAMIA.Pedido P WITH (NOLOCK)
                    WHERE P.iIdCliente = C.iIdCliente AND P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
                      AND P.vchTipoVenta IN ('PRESALE','ROUTESALE')
                      AND P.dtFechaNegocio BETWEEN C.dtAltaEfectiva AND DATEADD(MONTH, 1, C.dtAltaEfectiva)
                ) THEN 1 ELSE 0 END AS bM1,
                CASE WHEN EXISTS (
                    SELECT 1 FROM TAMIA.Pedido P WITH (NOLOCK)
                    WHERE P.iIdCliente = C.iIdCliente AND P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
                      AND P.vchTipoVenta IN ('PRESALE','ROUTESALE')
                      AND P.dtFechaNegocio BETWEEN C.dtAltaEfectiva AND DATEADD(MONTH, 3, C.dtAltaEfectiva)
                ) THEN 1 ELSE 0 END AS bM3,
                CASE WHEN EXISTS (
                    SELECT 1 FROM TAMIA.Pedido P WITH (NOLOCK)
                    WHERE P.iIdCliente = C.iIdCliente AND P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
                      AND P.vchTipoVenta IN ('PRESALE','ROUTESALE')
                      AND P.dtFechaNegocio BETWEEN C.dtAltaEfectiva AND DATEADD(MONTH, 6, C.dtAltaEfectiva)
                ) THEN 1 ELSE 0 END AS bM6
            FROM Coh C
        )
        INSERT INTO #Result (vchTipoRegistro, vchClave, vchEtiqueta, iEntero, dcValor, dcValorSecundario, mValor)
        SELECT
            'COHORTE', 'COHORTE',
            CONVERT(VARCHAR(7), A.dtMesAlta, 120), -- yyyy-MM (UI puede formatear)
            COUNT(1),
            CAST(AVG(CAST(A.bM1 AS DECIMAL(9,4))) * 100.0 AS DECIMAL(18,4)),
            CAST(AVG(CAST(A.bM3 AS DECIMAL(9,4))) * 100.0 AS DECIMAL(18,4)),
            CAST(AVG(CAST(A.bM6 AS DECIMAL(9,4))) * 100.0 AS MONEY)
        FROM Activos A
        GROUP BY A.dtMesAlta;

        IF NOT EXISTS (SELECT 1 FROM #Result)
            INSERT INTO #Result (bResult, vchMessage) VALUES (0, 'No se encontraron clientes para el periodo.');

        DROP TABLE #Base;
    END TRY
    BEGIN CATCH
        INSERT INTO #Result (bResult, vchMessage)
        VALUES (0, CONCAT(ERROR_PROCEDURE(), ': ', ERROR_MESSAGE(), ' - Línea ', ERROR_LINE()));
    END CATCH;

    SELECT
        bResult, vchMessage, vchTipoRegistro, vchClave, vchEtiqueta,
        vchSegmento, vchZona, vchVendedor, mValor, dcValor, dcValorSecundario,
        iEntero, vchEstado, vchSubtitulo
    FROM #Result;

    DROP TABLE #Result;
END
GO
