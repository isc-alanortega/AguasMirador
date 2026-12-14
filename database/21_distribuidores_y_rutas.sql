/*
================================================================================
  AguasMirador — Módulo "Distribuidores y Rutas" (SQL Server 2022 / Esquema TAMIA)
  Archivo: database/21_distribuidores_y_rutas.sql
  Fecha: 2026-12-14
  Propósito:
    1. Saneamiento de TAMIA.ProductoAtributo (fracciones 1/2L -> 500 ml = 0.50 L,
       limpieza de sabores cortados ' 1/' y A1/4 L Caja de cuartito = 3.00 L).
    2. TAMIA.spGetDistribuidoresResumen      -> Directorio de distribuidores + KPIs.
    3. TAMIA.spGetDistribuidorPerfil         -> Perfil, KPIs, mix SKU/presentación,
                                                rutas habituales (Zona x Día) y jornadas reales.
    4. TAMIA.spGetDistribuidorRutaItinerario -> Secuencia ordenada #1..#N por mediana
                                                horaria (habitual) o cronológica exacta (replay) + GPS.
    5. TAMIA.spGetDistribuidorCartera        -> Cartera completa de clientes del distribuidor.
================================================================================
*/

SET NOCOUNT ON;
GO

/* ============================================================================
   1. SANEAMIENTO IDEMPOTENTE DE TAMIA.ProductoAtributo (1/2L = 0.5 L / 500 ml)
============================================================================ */
UPDATE PA
SET
    PA.dcLitrosPorUnidad = 0.5000,
    PA.vchPresentacion   = '500 ml',
    PA.vchSabor          = LTRIM(RTRIM(
                               REPLACE(
                                   REPLACE(
                                       REPLACE(PR.vchDescripcion, 'Agua ', ''),
                                   '1/2L', ''),
                               '1/2 L', '')
                           ))
FROM TAMIA.ProductoAtributo PA
INNER JOIN TAMIA.Producto PR ON PR.iIdProducto = PA.iIdProducto
WHERE PR.vchCodigo LIKE '%1/2L%'
   OR PR.vchDescripcion LIKE '%1/2L%'
   OR PR.vchDescripcion LIKE '%1/2 L%';

UPDATE PA
SET
    PA.dcLitrosPorUnidad = 3.0000,
    PA.vchPresentacion   = 'Caja 1/4 L',
    PA.vchSabor          = 'Cuartito (Caja)'
FROM TAMIA.ProductoAtributo PA
INNER JOIN TAMIA.Producto PR ON PR.iIdProducto = PA.iIdProducto
WHERE PR.vchCodigo LIKE '%1/4%'
   OR PR.vchDescripcion LIKE '%Cuartito%';

UPDATE PA
SET
    PA.dcLitrosPorUnidad = 1.0000,
    PA.vchPresentacion   = '1 L',
    PA.vchSabor          = LTRIM(RTRIM(
                               REPLACE(
                                   REPLACE(PR.vchDescripcion, 'Agua ', ''),
                               ' 1L', '')
                           ))
FROM TAMIA.ProductoAtributo PA
INNER JOIN TAMIA.Producto PR ON PR.iIdProducto = PA.iIdProducto
WHERE (PR.vchCodigo LIKE '%1L' OR PR.vchDescripcion LIKE '% 1L')
  AND PR.vchCodigo NOT LIKE '%1/2%'
  AND PR.vchCodigo NOT LIKE '%1/4%'
  AND PR.vchDescripcion NOT LIKE '%1/2%'
  AND PR.vchDescripcion NOT LIKE '%1/4%';
GO

/* ============================================================================
   2. TAMIA.spGetDistribuidoresResumen
   Propósito: Directorio activo de distribuidores (incluyendo Admin en ruta),
              zonas atendidas, cantidad de rutas habituales (Zona x Día),
              cartera titular sin duplicidad, venta, litros, unidades,
              cobertura real de cartera (%) y efectividad en visita (%).
============================================================================ */
IF OBJECT_ID(N'TAMIA.spGetDistribuidoresResumen') IS NULL
    EXEC(N'CREATE PROCEDURE TAMIA.spGetDistribuidoresResumen AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAMIA.spGetDistribuidoresResumen
(
    @iIdEmpresa     INT = 1,
    @dtFechaInicio  DATE,
    @dtFechaFin     DATE
)
AS
BEGIN
    SET NOCOUNT ON;

    CREATE TABLE #Result
    (
        bResult                     BIT DEFAULT (1),
        vchMessage                  VARCHAR(500) DEFAULT (''),
        iIdUsuario                  INT DEFAULT (0),
        biIdHandy                   BIGINT DEFAULT (0),
        vchNombre                   VARCHAR(150) DEFAULT (''),
        vchRol                      VARCHAR(80) DEFAULT (''),
        vchTelefono                 VARCHAR(40) DEFAULT (''),
        bActivo                     BIT DEFAULT (1),
        vchZonas                    VARCHAR(500) DEFAULT (''),
        iTotalZonas                 INT DEFAULT (0),
        iRutasAsignadas             INT DEFAULT (0),
        iJornadasPeriodo            INT DEFAULT (0),
        iClientesAsignados          INT DEFAULT (0),
        iClientesVisitadosPeriodo   INT DEFAULT (0),
        dcCoberturaCarteraPct       DECIMAL(9,2) DEFAULT (0),
        mVentaNeta                  MONEY DEFAULT (0),
        mVentaAnterior              MONEY DEFAULT (0),
        dcVariacionVentaPct         DECIMAL(9,2) DEFAULT (0),
        dcLitrosVendidos            DECIMAL(18,2) DEFAULT (0),
        dcUnidadesVendidas          DECIMAL(18,2) DEFAULT (0),
        iTotalPedidos               INT DEFAULT (0),
        mTicketPromedio             MONEY DEFAULT (0),
        iVisitasRealizadas          INT DEFAULT (0),
        iVisitasConVenta            INT DEFAULT (0),
        dcEfectividadVisitasPct     DECIMAL(9,2) DEFAULT (0),
        mMetaSemanal                MONEY DEFAULT (0),
        dtUltimaActividad           DATE DEFAULT ('1900-01-01')
    );

    BEGIN TRY
        IF @iIdEmpresa <= 0 SET @iIdEmpresa = 1;
        IF @dtFechaFin < @dtFechaInicio
        BEGIN
            DECLARE @tmp DATE = @dtFechaInicio;
            SET @dtFechaInicio = @dtFechaFin;
            SET @dtFechaFin = @tmp;
        END

        DECLARE @iDias INT = DATEDIFF(DAY, @dtFechaInicio, @dtFechaFin) + 1;
        IF @iDias <= 0 SET @iDias = 1;
        DECLARE @dtPrevInicio DATE = DATEADD(DAY, -@iDias, @dtFechaInicio);
        DECLARE @dtPrevFin    DATE = DATEADD(DAY, -1, @dtFechaInicio);

        DECLARE @dtRef DATE = ISNULL(
            (SELECT MAX(dtFechaNegocio) FROM TAMIA.Visita WITH (NOLOCK) WHERE iIdEmpresa = @iIdEmpresa AND bDeleted = 0),
            CAST(GETDATE() AS DATE)
        );
        DECLARE @dtReciente DATE = DATEADD(DAY, -45, @dtRef);

        -- Interacciones recientes (45 días) e históricas para titularidad limpia de cada cliente
        SELECT
            E.iIdCliente,
            C.iIdZona,
            E.iIdUsuario,
            SUM(CASE WHEN E.dtFecha >= @dtReciente THEN 1 ELSE 0 END) AS iActReciente,
            COUNT(1) AS iActHist,
            MAX(E.dtFecha) AS dtUltima
        INTO #Interacciones
        FROM
        (
            SELECT iIdCliente, iIdUsuario, dtFechaNegocio AS dtFecha
            FROM TAMIA.Visita WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND bDeleted = 0 AND iIdCliente > 0 AND iIdUsuario > 0
            UNION ALL
            SELECT iIdCliente, iIdUsuario, dtFechaNegocio AS dtFecha
            FROM TAMIA.Pedido WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND bDeleted = 0 AND vchEstatusOperativo <> 'CANCELLED'
              AND iIdCliente > 0 AND iIdUsuario > 0
        ) E
        INNER JOIN TAMIA.Cliente C WITH (NOLOCK) ON C.iIdCliente = E.iIdCliente
        WHERE C.iIdEmpresa = @iIdEmpresa
          AND C.bDeleted = 0
          AND C.bEnabled = 1
          AND C.vchCodigo NOT LIKE 'HandyProbe%'
          AND C.vchDescripcion NOT LIKE '%HandyProbe%'
        GROUP BY E.iIdCliente, C.iIdZona, E.iIdUsuario;

        -- Titular dominante por Zona (últimos 45 días, fallback histórico) para clientes sin visita reciente
        ;WITH ZonaRank AS
        (
            SELECT
                iIdZona,
                iIdUsuario,
                ROW_NUMBER() OVER (
                    PARTITION BY iIdZona
                    ORDER BY SUM(iActReciente) DESC, SUM(iActHist) DESC, MAX(dtUltima) DESC, iIdUsuario ASC
                ) AS rn
            FROM #Interacciones
            WHERE iIdZona > 0
            GROUP BY iIdZona, iIdUsuario
        )
        SELECT iIdZona, iIdUsuario AS iIdUsuarioZona
        INTO #TitularZona
        FROM ZonaRank
        WHERE rn = 1;

        -- Titular por Cliente: 1º quien lo atiende en los últimos 45d; 2º titular actual de su Zona; 3º histórico
        ;WITH CliRec AS
        (
            SELECT iIdCliente, iIdUsuario,
                   ROW_NUMBER() OVER (PARTITION BY iIdCliente ORDER BY iActReciente DESC, dtUltima DESC, iIdUsuario ASC) AS rn
            FROM #Interacciones
            WHERE iActReciente > 0
        ),
        CliHist AS
        (
            SELECT iIdCliente, iIdUsuario,
                   ROW_NUMBER() OVER (PARTITION BY iIdCliente ORDER BY iActHist DESC, dtUltima DESC, iIdUsuario ASC) AS rn
            FROM #Interacciones
        )
        SELECT
            C.iIdCliente,
            C.iIdZona,
            COALESCE(CR.iIdUsuario, TZ.iIdUsuarioZona, CH.iIdUsuario, 1) AS iIdUsuarioTitular
        INTO #CarteraTitular
        FROM TAMIA.Cliente C WITH (NOLOCK)
        LEFT JOIN CliRec CR ON CR.iIdCliente = C.iIdCliente AND CR.rn = 1
        LEFT JOIN #TitularZona TZ ON TZ.iIdZona = C.iIdZona
        LEFT JOIN CliHist CH ON CH.iIdCliente = C.iIdCliente AND CH.rn = 1
        WHERE C.iIdEmpresa = @iIdEmpresa
          AND C.bDeleted = 0
          AND C.bEnabled = 1
          AND C.vchCodigo NOT LIKE 'HandyProbe%'
          AND C.vchDescripcion NOT LIKE '%HandyProbe%';

        -- Rutas habituales (Zona x Día ISO 1=Lun..7=Dom) operadas en los últimos 45 días (>= 3 visitas)
        SELECT
            V.iIdUsuario,
            C.iIdZona,
            (((DATEDIFF(DAY, '19000101', V.dtFechaNegocio) % 7) + 7) % 7) + 1 AS iDiaSemana,
            COUNT(1) AS iVisitasRuta
        INTO #RutasUsuario
        FROM TAMIA.Visita V WITH (NOLOCK)
        INNER JOIN TAMIA.Cliente C WITH (NOLOCK) ON C.iIdCliente = V.iIdCliente
        WHERE V.iIdEmpresa = @iIdEmpresa
          AND V.bDeleted = 0
          AND V.dtFechaNegocio >= @dtReciente
          AND C.bDeleted = 0
          AND C.vchCodigo NOT LIKE 'HandyProbe%'
        GROUP BY V.iIdUsuario, C.iIdZona, (((DATEDIFF(DAY, '19000101', V.dtFechaNegocio) % 7) + 7) % 7) + 1;

        -- Zonas por distribuidor (desde su cartera titular + rutas recientes)
        ;WITH ZonasDist AS
        (
            SELECT DISTINCT CT.iIdUsuarioTitular AS iIdUsuario, Z.iIdZona, Z.vchDescripcion AS vchZona
            FROM #CarteraTitular CT
            INNER JOIN TAMIA.Zona Z WITH (NOLOCK) ON Z.iIdZona = CT.iIdZona
            WHERE Z.bDeleted = 0 AND LEN(LTRIM(RTRIM(Z.vchDescripcion))) > 0
            UNION
            SELECT DISTINCT RU.iIdUsuario, Z.iIdZona, Z.vchDescripcion AS vchZona
            FROM #RutasUsuario RU
            INNER JOIN TAMIA.Zona Z WITH (NOLOCK) ON Z.iIdZona = RU.iIdZona
            WHERE RU.iVisitasRuta >= 3 AND Z.bDeleted = 0 AND LEN(LTRIM(RTRIM(Z.vchDescripcion))) > 0
        )
        SELECT
            iIdUsuario,
            COUNT(1) AS iTotalZonas,
            STRING_AGG(vchZona, ', ') WITHIN GROUP (ORDER BY vchZona) AS vchZonas
        INTO #ZonasTexto
        FROM ZonasDist
        GROUP BY iIdUsuario;

        -- Ventas, litros y unidades en el periodo actual y periodo anterior
        SELECT
            P.iIdUsuario,
            SUM(CASE WHEN P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin THEN P.mTotal ELSE 0 END) AS mVentaNeta,
            SUM(CASE WHEN P.dtFechaNegocio BETWEEN @dtPrevInicio AND @dtPrevFin THEN P.mTotal ELSE 0 END) AS mVentaAnterior,
            SUM(CASE WHEN P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin THEN 1 ELSE 0 END) AS iTotalPedidos,
            MAX(P.dtFechaNegocio) AS dtUltimoPedido
        INTO #VentasPed
        FROM TAMIA.Pedido P WITH (NOLOCK)
        INNER JOIN TAMIA.Cliente C WITH (NOLOCK) ON C.iIdCliente = P.iIdCliente
        WHERE P.iIdEmpresa = @iIdEmpresa
          AND P.bDeleted = 0
          AND P.vchEstatusOperativo <> 'CANCELLED'
          AND P.vchTipoVenta IN ('PRESALE', 'ROUTESALE')
          AND P.dtFechaNegocio BETWEEN @dtPrevInicio AND @dtFechaFin
          AND C.vchCodigo NOT LIKE 'HandyProbe%'
        GROUP BY P.iIdUsuario;

        SELECT
            P.iIdUsuario,
            SUM(CASE WHEN PD.bDevolucion = 0 THEN PD.dcCantidad ELSE 0 END) AS dcUnidades,
            SUM(CASE WHEN PD.bDevolucion = 0 THEN PD.dcCantidad * ISNULL(NULLIF(PA.dcLitrosPorUnidad, 0), 1.0) ELSE 0 END) AS dcLitros
        INTO #VolumenPed
        FROM TAMIA.Pedido P WITH (NOLOCK)
        INNER JOIN TAMIA.PedidoDetalle PD WITH (NOLOCK) ON PD.iIdPedido = P.iIdPedido
        INNER JOIN TAMIA.Cliente C WITH (NOLOCK) ON C.iIdCliente = P.iIdCliente
        LEFT JOIN TAMIA.ProductoAtributo PA WITH (NOLOCK) ON PA.iIdProducto = PD.iIdProducto
        WHERE P.iIdEmpresa = @iIdEmpresa
          AND P.bDeleted = 0
          AND P.vchEstatusOperativo <> 'CANCELLED'
          AND P.vchTipoVenta IN ('PRESALE', 'ROUTESALE')
          AND P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
          AND C.vchCodigo NOT LIKE 'HandyProbe%'
        GROUP BY P.iIdUsuario;

        -- Visitas y clientes únicos de SU propia cartera titular visitados en el periodo
        SELECT
            V.iIdUsuario,
            COUNT(1) AS iVisitas,
            SUM(CASE WHEN ISNULL(RV.bEfectivo, 0) = 1 THEN 1 ELSE 0 END) AS iVisitasEfectivas,
            COUNT(DISTINCT CASE WHEN CT.iIdUsuarioTitular = V.iIdUsuario THEN V.iIdCliente END) AS iClientesVisitados,
            MAX(V.dtFechaNegocio) AS dtUltimaVisita
        INTO #VisitasPer
        FROM TAMIA.Visita V WITH (NOLOCK)
        INNER JOIN TAMIA.Cliente C WITH (NOLOCK) ON C.iIdCliente = V.iIdCliente
        LEFT JOIN #CarteraTitular CT ON CT.iIdCliente = V.iIdCliente
        LEFT JOIN TAMIA.ResultadoVisita RV WITH (NOLOCK) ON RV.iIdResultadoVisita = V.iIdResultadoVisita
        WHERE V.iIdEmpresa = @iIdEmpresa
          AND V.bDeleted = 0
          AND V.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
          AND C.vchCodigo NOT LIKE 'HandyProbe%'
        GROUP BY V.iIdUsuario;

        -- Última meta semanal configurada por usuario
        ;WITH MetaUlt AS
        (
            SELECT iIdUsuario, mMeta,
                   ROW_NUMBER() OVER (PARTITION BY iIdUsuario ORDER BY dtInicio DESC, iIdMetaVenta DESC) AS rn
            FROM TAMIA.MetaVenta WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND bDeleted = 0
        )
        SELECT iIdUsuario, mMeta INTO #Metas FROM MetaUlt WHERE rn = 1;

        INSERT INTO #Result
        (
            iIdUsuario, biIdHandy, vchNombre, vchRol, vchTelefono, bActivo,
            vchZonas, iTotalZonas, iRutasAsignadas, iJornadasPeriodo,
            iClientesAsignados, iClientesVisitadosPeriodo, dcCoberturaCarteraPct,
            mVentaNeta, mVentaAnterior, dcVariacionVentaPct,
            dcLitrosVendidos, dcUnidadesVendidas, iTotalPedidos, mTicketPromedio,
            iVisitasRealizadas, iVisitasConVenta, dcEfectividadVisitasPct,
            mMetaSemanal, dtUltimaActividad
        )
        SELECT
            U.iIdUsuario,
            U.biIdHandy,
            U.vchNombre,
            CASE
                WHEN U.vchRol LIKE '%Admin%' THEN 'Admin / Ruta'
                WHEN LEN(LTRIM(RTRIM(U.vchRol))) = 0 THEN 'Distribuidor en ruta'
                ELSE U.vchRol
            END AS vchRol,
            U.vchTelefono,
            U.bEnabled,
            ISNULL(ZT.vchZonas, 'Sin zona reciente'),
            ISNULL(ZT.iTotalZonas, 0),
            ISNULL(
                NULLIF((SELECT COUNT(1) FROM #RutasUsuario RU WHERE RU.iIdUsuario = U.iIdUsuario AND RU.iVisitasRuta >= 3), 0),
                (SELECT COUNT(1) FROM #RutasUsuario RU WHERE RU.iIdUsuario = U.iIdUsuario)
            ) AS iRutasAsignadas,
            (SELECT COUNT(1) FROM TAMIA.Ruta R WITH (NOLOCK)
             WHERE R.iIdEmpresa = @iIdEmpresa AND R.bDeleted = 0 AND R.bCancelada = 0
               AND R.iIdUsuario = U.iIdUsuario AND R.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin) AS iJornadasPeriodo,
            ISNULL(CAR.iClientesAsignados, 0),
            ISNULL(VP.iClientesVisitados, 0),
            CASE
                WHEN ISNULL(CAR.iClientesAsignados, 0) = 0 THEN 0
                WHEN ISNULL(VP.iClientesVisitados, 0) >= CAR.iClientesAsignados THEN 100.00
                ELSE CAST((CAST(ISNULL(VP.iClientesVisitados, 0) AS DECIMAL(18,4)) / CAR.iClientesAsignados) * 100.0 AS DECIMAL(9,2))
            END AS dcCoberturaCarteraPct,
            ISNULL(VEN.mVentaNeta, 0),
            ISNULL(VEN.mVentaAnterior, 0),
            CASE
                WHEN ISNULL(VEN.mVentaAnterior, 0) <= 0 THEN (CASE WHEN ISNULL(VEN.mVentaNeta, 0) > 0 THEN 100.00 ELSE 0 END)
                ELSE CAST(((ISNULL(VEN.mVentaNeta, 0) - VEN.mVentaAnterior) / VEN.mVentaAnterior) * 100.0 AS DECIMAL(9,2))
            END AS dcVariacionVentaPct,
            CAST(ISNULL(VOL.dcLitros, 0) AS DECIMAL(18,2)),
            CAST(ISNULL(VOL.dcUnidades, 0) AS DECIMAL(18,2)),
            ISNULL(VEN.iTotalPedidos, 0),
            CASE
                WHEN ISNULL(VEN.iTotalPedidos, 0) = 0 THEN 0
                ELSE ISNULL(VEN.mVentaNeta, 0) / VEN.iTotalPedidos
            END AS mTicketPromedio,
            ISNULL(VP.iVisitas, 0),
            ISNULL(VP.iVisitasEfectivas, 0),
            CASE
                WHEN ISNULL(VP.iVisitas, 0) = 0 THEN 0
                ELSE CAST((CAST(ISNULL(VP.iVisitasEfectivas, 0) AS DECIMAL(18,4)) / VP.iVisitas) * 100.0 AS DECIMAL(9,2))
            END AS dcEfectividadVisitasPct,
            ISNULL(M.mMeta, 0),
            ISNULL(
                (SELECT MAX(dtMax) FROM (VALUES (VEN.dtUltimoPedido), (VP.dtUltimaVisita)) AS T(dtMax) WHERE dtMax IS NOT NULL),
                '1900-01-01'
            )
        FROM TAMIA.Usuario U WITH (NOLOCK)
        LEFT JOIN (SELECT iIdUsuarioTitular AS iIdUsuario, COUNT(1) AS iClientesAsignados FROM #CarteraTitular GROUP BY iIdUsuarioTitular) CAR
            ON CAR.iIdUsuario = U.iIdUsuario
        LEFT JOIN #ZonasTexto ZT ON ZT.iIdUsuario = U.iIdUsuario
        LEFT JOIN #VentasPed VEN ON VEN.iIdUsuario = U.iIdUsuario
        LEFT JOIN #VolumenPed VOL ON VOL.iIdUsuario = U.iIdUsuario
        LEFT JOIN #VisitasPer VP ON VP.iIdUsuario = U.iIdUsuario
        LEFT JOIN #Metas M ON M.iIdUsuario = U.iIdUsuario
        WHERE U.iIdEmpresa = @iIdEmpresa
          AND U.bDeleted = 0
          AND U.bEnabled = 1
          AND U.vchNombre NOT LIKE '%HandyProbe%'
        ORDER BY ISNULL(VEN.mVentaNeta, 0) DESC, ISNULL(CAR.iClientesAsignados, 0) DESC, U.iIdUsuario ASC;

        IF NOT EXISTS (SELECT 1 FROM #Result)
        BEGIN
            INSERT INTO #Result (bResult, vchMessage) VALUES (0, 'No se encontraron distribuidores activos.');
        END
    END TRY
    BEGIN CATCH
        DELETE FROM #Result;
        INSERT INTO #Result (bResult, vchMessage)
        VALUES (0, CONCAT(ERROR_PROCEDURE(), ': ', ERROR_MESSAGE()));
    END CATCH;

    SELECT * FROM #Result;
    DROP TABLE #Result;
END
GO

/* ============================================================================
   3. TAMIA.spGetDistribuidorPerfil
   Propósito: Alimenta la Vista de Detalle del Distribuidor en una sola llamada:
     - PERFIL        -> KPIs de ventas, litros, unidades, cobertura y efectividad.
     - PRODUCTO      -> Mix de SKUs/presentaciones individualizadas (1 L vs 500 ml).
     - RUTA_HABITUAL -> Rutas operativas detectadas (Zona x Día de semana).
     - JORNADA_REAL  -> Últimas 25 corridas diarias reales para modo Replay GPS.
============================================================================ */
IF OBJECT_ID(N'TAMIA.spGetDistribuidorPerfil') IS NULL
    EXEC(N'CREATE PROCEDURE TAMIA.spGetDistribuidorPerfil AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAMIA.spGetDistribuidorPerfil
(
    @iIdEmpresa     INT = 1,
    @iIdUsuario     INT,
    @dtFechaInicio  DATE,
    @dtFechaFin     DATE
)
AS
BEGIN
    SET NOCOUNT ON;

    CREATE TABLE #Result
    (
        bResult             BIT DEFAULT (1),
        vchMessage          VARCHAR(500) DEFAULT (''),
        vchTipoRegistro     VARCHAR(25) DEFAULT (''),
        iIdUsuario          INT DEFAULT (0),
        iIdProducto         INT DEFAULT (0),
        iIdZona             INT DEFAULT (0),
        iDiaSemana          INT DEFAULT (0),
        vchCodigo           VARCHAR(60) DEFAULT (''),
        vchNombre           VARCHAR(200) DEFAULT (''),
        vchRol              VARCHAR(80) DEFAULT (''),
        vchTelefono         VARCHAR(40) DEFAULT (''),
        vchSabor            VARCHAR(100) DEFAULT (''),
        vchPresentacion     VARCHAR(80) DEFAULT (''),
        vchZona             VARCHAR(150) DEFAULT (''),
        vchColorZona        VARCHAR(20) DEFAULT ('#F27A1A'),
        vchDiaSemana        VARCHAR(30) DEFAULT (''),
        vchHorario          VARCHAR(80) DEFAULT (''),
        dtFecha             DATE DEFAULT ('1900-01-01'),
        mVentaNeta          MONEY DEFAULT (0),
        mVentaAnterior      MONEY DEFAULT (0),
        dcVariacionPct      DECIMAL(9,2) DEFAULT (0),
        dcLitros            DECIMAL(18,2) DEFAULT (0),
        dcUnidades          DECIMAL(18,2) DEFAULT (0),
        dcParticipacionPct  DECIMAL(9,2) DEFAULT (0),
        iPedidos            INT DEFAULT (0),
        mTicketPromedio     MONEY DEFAULT (0),
        iVisitas            INT DEFAULT (0),
        iVisitasEfectivas   INT DEFAULT (0),
        dcEfectividadPct    DECIMAL(9,2) DEFAULT (0),
        iClientesAsignados  INT DEFAULT (0),
        iClientesAtendidos  INT DEFAULT (0),
        dcCoberturaPct      DECIMAL(9,2) DEFAULT (0),
        iClientesEnRiesgo   INT DEFAULT (0),
        iJornadas           INT DEFAULT (0),
        mMetaSemanal        MONEY DEFAULT (0)
    );

    BEGIN TRY
        IF @iIdEmpresa <= 0 SET @iIdEmpresa = 1;
        IF ISNULL(@iIdUsuario, 0) <= 0
        BEGIN
            INSERT INTO #Result (bResult, vchMessage) VALUES (0, 'Debe indicar un distribuidor válido.');
            SELECT * FROM #Result; DROP TABLE #Result; RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM TAMIA.Usuario WITH (NOLOCK) WHERE iIdEmpresa = @iIdEmpresa AND iIdUsuario = @iIdUsuario AND bDeleted = 0)
        BEGIN
            INSERT INTO #Result (bResult, vchMessage) VALUES (0, 'El distribuidor solicitado no existe.');
            SELECT * FROM #Result; DROP TABLE #Result; RETURN;
        END

        IF @dtFechaFin < @dtFechaInicio
        BEGIN
            DECLARE @t DATE = @dtFechaInicio;
            SET @dtFechaInicio = @dtFechaFin;
            SET @dtFechaFin = @t;
        END

        DECLARE @iDias INT = DATEDIFF(DAY, @dtFechaInicio, @dtFechaFin) + 1;
        IF @iDias <= 0 SET @iDias = 1;
        DECLARE @dtPrevInicio DATE = DATEADD(DAY, -@iDias, @dtFechaInicio);
        DECLARE @dtPrevFin    DATE = DATEADD(DAY, -1, @dtFechaInicio);

        DECLARE @dtRef DATE = ISNULL(
            (SELECT MAX(dtFechaNegocio) FROM TAMIA.Visita WITH (NOLOCK) WHERE iIdEmpresa = @iIdEmpresa AND bDeleted = 0),
            CAST(GETDATE() AS DATE)
        );
        DECLARE @dtReciente45 DATE = DATEADD(DAY, -45, @dtRef);
        DECLARE @dtReciente60 DATE = DATEADD(DAY, -60, @dtRef);

        -- Colores oficiales de cada zona desde JSON crudo de Cliente (con fallback Mirador)
        SELECT
            Z.iIdZona,
            Z.vchDescripcion AS vchZona,
            ISNULL(
                NULLIF(MAX(CASE WHEN ISJSON(C.nvchJsonRaw) = 1 THEN JSON_VALUE(C.nvchJsonRaw, '$.zone.color') END), ''),
                '#F27A1A'
            ) AS vchColorZona
        INTO #ZonaColor
        FROM TAMIA.Zona Z WITH (NOLOCK)
        LEFT JOIN TAMIA.Cliente C WITH (NOLOCK) ON C.iIdZona = Z.iIdZona AND C.bDeleted = 0
        WHERE Z.iIdEmpresa = @iIdEmpresa AND Z.bDeleted = 0
        GROUP BY Z.iIdZona, Z.vchDescripcion;

        -- Cartera titular del distribuidor
        SELECT
            E.iIdCliente, C.iIdZona, E.iIdUsuario,
            SUM(CASE WHEN E.dtFecha >= @dtReciente45 THEN 1 ELSE 0 END) AS iActReciente,
            COUNT(1) AS iActHist,
            MAX(E.dtFecha) AS dtUltima
        INTO #Inter
        FROM
        (
            SELECT iIdCliente, iIdUsuario, dtFechaNegocio AS dtFecha
            FROM TAMIA.Visita WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND bDeleted = 0 AND iIdCliente > 0 AND iIdUsuario > 0
            UNION ALL
            SELECT iIdCliente, iIdUsuario, dtFechaNegocio AS dtFecha
            FROM TAMIA.Pedido WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND bDeleted = 0 AND vchEstatusOperativo <> 'CANCELLED'
              AND iIdCliente > 0 AND iIdUsuario > 0
        ) E
        INNER JOIN TAMIA.Cliente C WITH (NOLOCK) ON C.iIdCliente = E.iIdCliente
        WHERE C.iIdEmpresa = @iIdEmpresa AND C.bDeleted = 0 AND C.bEnabled = 1
          AND C.vchCodigo NOT LIKE 'HandyProbe%' AND C.vchDescripcion NOT LIKE '%HandyProbe%'
        GROUP BY E.iIdCliente, C.iIdZona, E.iIdUsuario;

        ;WITH ZR AS
        (
            SELECT iIdZona, iIdUsuario,
                   ROW_NUMBER() OVER (PARTITION BY iIdZona ORDER BY SUM(iActReciente) DESC, SUM(iActHist) DESC, MAX(dtUltima) DESC, iIdUsuario ASC) AS rn
            FROM #Inter WHERE iIdZona > 0 GROUP BY iIdZona, iIdUsuario
        )
        SELECT iIdZona, iIdUsuario INTO #TZ FROM ZR WHERE rn = 1;

        ;WITH CR AS
        (
            SELECT iIdCliente, iIdUsuario,
                   ROW_NUMBER() OVER (PARTITION BY iIdCliente ORDER BY iActReciente DESC, dtUltima DESC, iIdUsuario ASC) AS rn
            FROM #Inter WHERE iActReciente > 0
        ),
        CH AS
        (
            SELECT iIdCliente, iIdUsuario,
                   ROW_NUMBER() OVER (PARTITION BY iIdCliente ORDER BY iActHist DESC, dtUltima DESC, iIdUsuario ASC) AS rn
            FROM #Inter
        )
        SELECT
            C.iIdCliente,
            C.iIdZona,
            COALESCE(CR.iIdUsuario, TZ.iIdUsuario, CH.iIdUsuario, 1) AS iIdUsuarioTitular,
            (SELECT MAX(P.dtFechaNegocio) FROM TAMIA.Pedido P WITH (NOLOCK)
             WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0 AND P.vchEstatusOperativo <> 'CANCELLED'
               AND P.vchTipoVenta IN ('PRESALE','ROUTESALE') AND P.iIdCliente = C.iIdCliente) AS dtUltimaCompraGlobal
        INTO #MiCartera
        FROM TAMIA.Cliente C WITH (NOLOCK)
        LEFT JOIN CR ON CR.iIdCliente = C.iIdCliente AND CR.rn = 1
        LEFT JOIN #TZ TZ ON TZ.iIdZona = C.iIdZona
        LEFT JOIN CH ON CH.iIdCliente = C.iIdCliente AND CH.rn = 1
        WHERE C.iIdEmpresa = @iIdEmpresa AND C.bDeleted = 0 AND C.bEnabled = 1
          AND C.vchCodigo NOT LIKE 'HandyProbe%' AND C.vchDescripcion NOT LIKE '%HandyProbe%'
          AND COALESCE(CR.iIdUsuario, TZ.iIdUsuario, CH.iIdUsuario, 1) = @iIdUsuario;

        DECLARE @iClientesAsignados INT = (SELECT COUNT(1) FROM #MiCartera);
        DECLARE @iClientesEnRiesgo  INT = (
            SELECT COUNT(1) FROM #MiCartera
            WHERE dtUltimaCompraGlobal IS NULL OR DATEDIFF(DAY, dtUltimaCompraGlobal, @dtRef) > 21
        );

        -- KPIs del periodo para el distribuidor
        DECLARE @mVenta MONEY = 0, @mVentaAnt MONEY = 0, @iPed INT = 0;
        DECLARE @dcUnid DECIMAL(18,2) = 0, @dcLit DECIMAL(18,2) = 0;
        DECLARE @iVis INT = 0, @iVisEf INT = 0, @iCliAtendidos INT = 0;

        SELECT
            @mVenta = ISNULL(SUM(CASE WHEN P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin THEN P.mTotal ELSE 0 END), 0),
            @mVentaAnt = ISNULL(SUM(CASE WHEN P.dtFechaNegocio BETWEEN @dtPrevInicio AND @dtPrevFin THEN P.mTotal ELSE 0 END), 0),
            @iPed = ISNULL(SUM(CASE WHEN P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin THEN 1 ELSE 0 END), 0)
        FROM TAMIA.Pedido P WITH (NOLOCK)
        INNER JOIN TAMIA.Cliente C WITH (NOLOCK) ON C.iIdCliente = P.iIdCliente
        WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
          AND P.vchEstatusOperativo <> 'CANCELLED'
          AND P.vchTipoVenta IN ('PRESALE', 'ROUTESALE')
          AND P.iIdUsuario = @iIdUsuario
          AND P.dtFechaNegocio BETWEEN @dtPrevInicio AND @dtFechaFin
          AND C.vchCodigo NOT LIKE 'HandyProbe%';

        SELECT
            @dcUnid = CAST(ISNULL(SUM(CASE WHEN PD.bDevolucion = 0 THEN PD.dcCantidad ELSE 0 END), 0) AS DECIMAL(18,2)),
            @dcLit  = CAST(ISNULL(SUM(CASE WHEN PD.bDevolucion = 0 THEN PD.dcCantidad * ISNULL(NULLIF(PA.dcLitrosPorUnidad, 0), 1.0) ELSE 0 END), 0) AS DECIMAL(18,2))
        FROM TAMIA.Pedido P WITH (NOLOCK)
        INNER JOIN TAMIA.PedidoDetalle PD WITH (NOLOCK) ON PD.iIdPedido = P.iIdPedido
        INNER JOIN TAMIA.Cliente C WITH (NOLOCK) ON C.iIdCliente = P.iIdCliente
        LEFT JOIN TAMIA.ProductoAtributo PA WITH (NOLOCK) ON PA.iIdProducto = PD.iIdProducto
        WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
          AND P.vchEstatusOperativo <> 'CANCELLED'
          AND P.vchTipoVenta IN ('PRESALE', 'ROUTESALE')
          AND P.iIdUsuario = @iIdUsuario
          AND P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
          AND C.vchCodigo NOT LIKE 'HandyProbe%';

        SELECT
            @iVis = COUNT(1),
            @iVisEf = ISNULL(SUM(CASE WHEN ISNULL(RV.bEfectivo, 0) = 1 THEN 1 ELSE 0 END), 0),
            @iCliAtendidos = COUNT(DISTINCT CASE WHEN MC.iIdCliente IS NOT NULL THEN V.iIdCliente END)
        FROM TAMIA.Visita V WITH (NOLOCK)
        INNER JOIN TAMIA.Cliente C WITH (NOLOCK) ON C.iIdCliente = V.iIdCliente
        LEFT JOIN #MiCartera MC ON MC.iIdCliente = V.iIdCliente
        LEFT JOIN TAMIA.ResultadoVisita RV WITH (NOLOCK) ON RV.iIdResultadoVisita = V.iIdResultadoVisita
        WHERE V.iIdEmpresa = @iIdEmpresa AND V.bDeleted = 0
          AND V.iIdUsuario = @iIdUsuario
          AND V.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
          AND C.vchCodigo NOT LIKE 'HandyProbe%';

        DECLARE @mMeta MONEY = ISNULL((
            SELECT TOP 1 mMeta FROM TAMIA.MetaVenta WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND bDeleted = 0 AND iIdUsuario = @iIdUsuario
            ORDER BY dtInicio DESC, iIdMetaVenta DESC
        ), 0);

        DECLARE @vchZonasDist VARCHAR(200) = ISNULL((
            SELECT STRING_AGG(ZC.vchZona, ', ') WITHIN GROUP (ORDER BY ZC.vchZona)
            FROM (SELECT DISTINCT iIdZona FROM #MiCartera WHERE iIdZona > 0) MZ
            INNER JOIN #ZonaColor ZC ON ZC.iIdZona = MZ.iIdZona
        ), 'Sin zona asignada');

        -- A) Registro PERFIL
        INSERT INTO #Result
        (
            vchTipoRegistro, iIdUsuario, vchNombre, vchRol, vchTelefono, vchZona,
            mVentaNeta, mVentaAnterior, dcVariacionPct,
            dcLitros, dcUnidades, iPedidos, mTicketPromedio,
            iVisitas, iVisitasEfectivas, dcEfectividadPct,
            iClientesAsignados, iClientesAtendidos, dcCoberturaPct,
            iClientesEnRiesgo, mMetaSemanal
        )
        SELECT
            'PERFIL',
            U.iIdUsuario,
            U.vchNombre,
            CASE WHEN U.vchRol LIKE '%Admin%' THEN 'Admin / Ruta'
                 WHEN LEN(LTRIM(RTRIM(U.vchRol))) = 0 THEN 'Distribuidor en ruta'
                 ELSE U.vchRol END,
            U.vchTelefono,
            LEFT(@vchZonasDist, 150),
            @mVenta,
            @mVentaAnt,
            CASE WHEN @mVentaAnt <= 0 THEN (CASE WHEN @mVenta > 0 THEN 100.00 ELSE 0 END)
                 ELSE CAST(((@mVenta - @mVentaAnt) / @mVentaAnt) * 100.0 AS DECIMAL(9,2)) END,
            @dcLit,
            @dcUnid,
            @iPed,
            CASE WHEN @iPed = 0 THEN 0 ELSE @mVenta / @iPed END,
            @iVis,
            @iVisEf,
            CASE WHEN @iVis = 0 THEN 0 ELSE CAST((CAST(@iVisEf AS DECIMAL(18,4)) / @iVis) * 100.0 AS DECIMAL(9,2)) END,
            @iClientesAsignados,
            @iCliAtendidos,
            CASE WHEN @iClientesAsignados = 0 THEN 0
                 WHEN @iCliAtendidos >= @iClientesAsignados THEN 100.00
                 ELSE CAST((CAST(@iCliAtendidos AS DECIMAL(18,4)) / @iClientesAsignados) * 100.0 AS DECIMAL(9,2)) END,
            @iClientesEnRiesgo,
            @mMeta
        FROM TAMIA.Usuario U WITH (NOLOCK)
        WHERE U.iIdEmpresa = @iIdEmpresa AND U.iIdUsuario = @iIdUsuario;

        -- B) Registros PRODUCTO (SKUs y presentaciones 1 L vs 500 ml individualizadas)
        INSERT INTO #Result
        (
            vchTipoRegistro, iIdUsuario, iIdProducto, vchCodigo, vchNombre,
            vchSabor, vchPresentacion, dcUnidades, dcLitros,
            mVentaNeta, dcParticipacionPct, iPedidos
        )
        SELECT
            'PRODUCTO',
            @iIdUsuario,
            PR.iIdProducto,
            PR.vchCodigo,
            PR.vchDescripcion,
            ISNULL(NULLIF(PA.vchSabor, ''), PR.vchDescripcion),
            ISNULL(NULLIF(PA.vchPresentacion, ''), '1 L'),
            CAST(SUM(PD.dcCantidad) AS DECIMAL(18,2)),
            CAST(SUM(PD.dcCantidad * ISNULL(NULLIF(PA.dcLitrosPorUnidad, 0), 1.0)) AS DECIMAL(18,2)),
            SUM(PD.mTotal),
            CASE WHEN @mVenta <= 0 THEN 0 ELSE CAST((SUM(PD.mTotal) / @mVenta) * 100.0 AS DECIMAL(9,2)) END,
            COUNT(DISTINCT P.iIdPedido)
        FROM TAMIA.Pedido P WITH (NOLOCK)
        INNER JOIN TAMIA.PedidoDetalle PD WITH (NOLOCK) ON PD.iIdPedido = P.iIdPedido
        INNER JOIN TAMIA.Producto PR WITH (NOLOCK) ON PR.iIdProducto = PD.iIdProducto
        INNER JOIN TAMIA.Cliente C WITH (NOLOCK) ON C.iIdCliente = P.iIdCliente
        LEFT JOIN TAMIA.ProductoAtributo PA WITH (NOLOCK) ON PA.iIdProducto = PR.iIdProducto
        WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
          AND P.vchEstatusOperativo <> 'CANCELLED'
          AND P.vchTipoVenta IN ('PRESALE', 'ROUTESALE')
          AND PD.bDevolucion = 0
          AND P.iIdUsuario = @iIdUsuario
          AND P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
          AND C.vchCodigo NOT LIKE 'HandyProbe%'
        GROUP BY PR.iIdProducto, PR.vchCodigo, PR.vchDescripcion, PA.vchSabor, PA.vchPresentacion
        ORDER BY SUM(PD.mTotal) DESC;

        -- C) Registros RUTA_HABITUAL (Zona x Día de semana en los últimos 60 días; fallback histórico si vacío)
        DECLARE @dtCorteRutas DATE = @dtReciente60;
        IF NOT EXISTS (
            SELECT 1 FROM TAMIA.Visita WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND bDeleted = 0 AND iIdUsuario = @iIdUsuario AND dtFechaNegocio >= @dtCorteRutas
        )
        BEGIN
            SET @dtCorteRutas = '2000-01-01';
        END

        ;WITH RutasRaw AS
        (
            SELECT
                C.iIdZona,
                (((DATEDIFF(DAY, '19000101', V.dtFechaNegocio) % 7) + 7) % 7) + 1 AS iDiaSemana,
                COUNT(DISTINCT V.iIdCliente) AS iClientesRuta,
                COUNT(DISTINCT V.dtFechaNegocio) AS iJornadas,
                COUNT(1) AS iVisitasRuta
            FROM TAMIA.Visita V WITH (NOLOCK)
            INNER JOIN TAMIA.Cliente C WITH (NOLOCK) ON C.iIdCliente = V.iIdCliente
            WHERE V.iIdEmpresa = @iIdEmpresa AND V.bDeleted = 0
              AND V.iIdUsuario = @iIdUsuario
              AND V.dtFechaNegocio >= @dtCorteRutas
              AND C.bDeleted = 0 AND C.vchCodigo NOT LIKE 'HandyProbe%'
            GROUP BY C.iIdZona, (((DATEDIFF(DAY, '19000101', V.dtFechaNegocio) % 7) + 7) % 7) + 1
        )
        INSERT INTO #Result
        (
            vchTipoRegistro, iIdUsuario, iIdZona, iDiaSemana,
            vchZona, vchColorZona, vchDiaSemana, vchNombre,
            iClientesAsignados, iJornadas, iVisitas
        )
        SELECT
            'RUTA_HABITUAL',
            @iIdUsuario,
            RR.iIdZona,
            RR.iDiaSemana,
            ISNULL(ZC.vchZona, 'Zona general'),
            ISNULL(ZC.vchColorZona, '#F27A1A'),
            CHOOSE(RR.iDiaSemana, 'Lunes', 'Martes', 'Miércoles', 'Jueves', 'Viernes', 'Sábado', 'Domingo'),
            CONCAT(
                CHOOSE(RR.iDiaSemana, 'Lunes', 'Martes', 'Miércoles', 'Jueves', 'Viernes', 'Sábado', 'Domingo'),
                ' · ',
                ISNULL(ZC.vchZona, 'Zona general')
            ),
            RR.iClientesRuta,
            RR.iJornadas,
            RR.iVisitasRuta
        FROM RutasRaw RR
        LEFT JOIN #ZonaColor ZC ON ZC.iIdZona = RR.iIdZona
        WHERE RR.iVisitasRuta >= 3
           OR NOT EXISTS (SELECT 1 FROM RutasRaw R2 WHERE R2.iVisitasRuta >= 3)
        ORDER BY RR.iDiaSemana ASC, RR.iClientesRuta DESC;

        -- D) Registros JORNADA_REAL (últimas 25 fechas reales con recorrido GPS en campo)
        ;WITH JornadasVis AS
        (
            SELECT TOP (25)
                V.dtFechaNegocio AS dtFecha,
                (((DATEDIFF(DAY, '19000101', V.dtFechaNegocio) % 7) + 7) % 7) + 1 AS iDiaSemana,
                COUNT(DISTINCT V.iIdCliente) AS iParadas,
                MIN(DATEADD(HOUR, -6, V.dtInicioUtc)) AS dtPrimerCheckInLocal,
                MAX(DATEADD(HOUR, -6, ISNULL(NULLIF(V.dtFinUtc, '1900-01-01'), V.dtInicioUtc))) AS dtUltimoCheckOutLocal,
                (
                    SELECT TOP 1 C2.iIdZona
                    FROM TAMIA.Visita V2 WITH (NOLOCK)
                    INNER JOIN TAMIA.Cliente C2 WITH (NOLOCK) ON C2.iIdCliente = V2.iIdCliente
                    WHERE V2.iIdEmpresa = @iIdEmpresa AND V2.bDeleted = 0
                      AND V2.iIdUsuario = @iIdUsuario AND V2.dtFechaNegocio = V.dtFechaNegocio
                    GROUP BY C2.iIdZona
                    ORDER BY COUNT(1) DESC
                ) AS iIdZonaPrincipal
            FROM TAMIA.Visita V WITH (NOLOCK)
            INNER JOIN TAMIA.Cliente C WITH (NOLOCK) ON C.iIdCliente = V.iIdCliente
            WHERE V.iIdEmpresa = @iIdEmpresa AND V.bDeleted = 0
              AND V.iIdUsuario = @iIdUsuario
              AND C.vchCodigo NOT LIKE 'HandyProbe%'
            GROUP BY V.dtFechaNegocio
            ORDER BY V.dtFechaNegocio DESC
        )
        INSERT INTO #Result
        (
            vchTipoRegistro, iIdUsuario, dtFecha, iDiaSemana, vchDiaSemana,
            iIdZona, vchZona, vchColorZona,
            iVisitas, iPedidos, mVentaNeta, vchHorario
        )
        SELECT
            'JORNADA_REAL',
            @iIdUsuario,
            JV.dtFecha,
            JV.iDiaSemana,
            CHOOSE(JV.iDiaSemana, 'Lunes', 'Martes', 'Miércoles', 'Jueves', 'Viernes', 'Sábado', 'Domingo'),
            ISNULL(JV.iIdZonaPrincipal, 0),
            ISNULL(ZC.vchZona, 'Ruta mixta'),
            ISNULL(ZC.vchColorZona, '#F27A1A'),
            JV.iParadas,
            ISNULL((
                SELECT COUNT(1) FROM TAMIA.Pedido P2 WITH (NOLOCK)
                WHERE P2.iIdEmpresa = @iIdEmpresa AND P2.bDeleted = 0
                  AND P2.vchEstatusOperativo <> 'CANCELLED'
                  AND P2.vchTipoVenta IN ('PRESALE','ROUTESALE')
                  AND P2.iIdUsuario = @iIdUsuario AND P2.dtFechaNegocio = JV.dtFecha
            ), 0),
            ISNULL((
                SELECT SUM(P2.mTotal) FROM TAMIA.Pedido P2 WITH (NOLOCK)
                WHERE P2.iIdEmpresa = @iIdEmpresa AND P2.bDeleted = 0
                  AND P2.vchEstatusOperativo <> 'CANCELLED'
                  AND P2.vchTipoVenta IN ('PRESALE','ROUTESALE')
                  AND P2.iIdUsuario = @iIdUsuario AND P2.dtFechaNegocio = JV.dtFecha
            ), 0),
            CONCAT(
                CONVERT(VARCHAR(5), JV.dtPrimerCheckInLocal, 108),
                ' – ',
                CONVERT(VARCHAR(5), JV.dtUltimoCheckOutLocal, 108)
            )
        FROM JornadasVis JV
        LEFT JOIN #ZonaColor ZC ON ZC.iIdZona = JV.iIdZonaPrincipal
        ORDER BY JV.dtFecha DESC;

    END TRY
    BEGIN CATCH
        DELETE FROM #Result;
        INSERT INTO #Result (bResult, vchMessage)
        VALUES (0, CONCAT(ERROR_PROCEDURE(), ': ', ERROR_MESSAGE()));
    END CATCH;

    SELECT * FROM #Result;
    DROP TABLE #Result;
END
GO

/* ============================================================================
   4. TAMIA.spGetDistribuidorRutaItinerario
   Propósito: Devuelve el itinerario secuencial numerado (#1, #2, #3...) y sus
              coordenadas GPS para el listado y el mapa interactivo Leaflet:
              - Si @dtFechaJornada > '1900-01-01' -> Replay cronológico real del día.
              - Si @dtFechaJornada IS NULL        -> Orden habitual por MEDIANA de hora
                                                     local de visita en (Zona, DíaSemana).
============================================================================ */
IF OBJECT_ID(N'TAMIA.spGetDistribuidorRutaItinerario') IS NULL
    EXEC(N'CREATE PROCEDURE TAMIA.spGetDistribuidorRutaItinerario AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAMIA.spGetDistribuidorRutaItinerario
(
    @iIdEmpresa     INT = 1,
    @iIdUsuario     INT,
    @iIdZona        INT = 0,
    @iDiaSemana     INT = 0,
    @dtFechaJornada DATE = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    CREATE TABLE #Result
    (
        bResult             BIT DEFAULT (1),
        vchMessage          VARCHAR(500) DEFAULT (''),
        iOrden              INT DEFAULT (0),
        iIdCliente          INT DEFAULT (0),
        vchCodigoCliente    VARCHAR(60) DEFAULT (''),
        vchCliente          VARCHAR(200) DEFAULT (''),
        vchEncargado        VARCHAR(150) DEFAULT (''),
        vchTelefono         VARCHAR(40) DEFAULT (''),
        vchGiro             VARCHAR(100) DEFAULT (''),
        iIdZona             INT DEFAULT (0),
        vchZona             VARCHAR(150) DEFAULT (''),
        vchColorZona        VARCHAR(20) DEFAULT ('#F27A1A'),
        vchDireccion        VARCHAR(350) DEFAULT (''),
        bTieneGps           BIT DEFAULT (0),
        dcLatitud           DECIMAL(9,6) DEFAULT (0),
        dcLongitud          DECIMAL(9,6) DEFAULT (0),
        vchHorarioHabitual  VARCHAR(80) DEFAULT (''),
        vchFrecuencia       VARCHAR(80) DEFAULT (''),
        dtUltimoPedido      DATE DEFAULT ('1900-01-01'),
        mUltimoPedido       MONEY DEFAULT (0),
        iIdUltimoPedido     INT DEFAULT (0),
        iDiasSinCompra      INT DEFAULT (0),
        vchEstadoCliente    VARCHAR(40) DEFAULT (''),
        vchResultadoVisita  VARCHAR(120) DEFAULT (''),
        iMinutosEstancia    INT DEFAULT (0)
    );

    BEGIN TRY
        IF @iIdEmpresa <= 0 SET @iIdEmpresa = 1;
        IF ISNULL(@iIdUsuario, 0) <= 0
        BEGIN
            INSERT INTO #Result (bResult, vchMessage) VALUES (0, 'Debe seleccionar un distribuidor.');
            SELECT * FROM #Result; DROP TABLE #Result; RETURN;
        END

        DECLARE @dtRef DATE = ISNULL(
            (SELECT MAX(dtFechaNegocio) FROM TAMIA.Visita WITH (NOLOCK) WHERE iIdEmpresa = @iIdEmpresa AND bDeleted = 0),
            CAST(GETDATE() AS DATE)
        );
        DECLARE @dtVentana60 DATE = DATEADD(DAY, -60, @dtRef);

        -- Colores oficiales por zona
        SELECT
            Z.iIdZona,
            Z.vchDescripcion AS vchZona,
            ISNULL(
                NULLIF(MAX(CASE WHEN ISJSON(C.nvchJsonRaw) = 1 THEN JSON_VALUE(C.nvchJsonRaw, '$.zone.color') END), ''),
                '#F27A1A'
            ) AS vchColorZona
        INTO #ZColor
        FROM TAMIA.Zona Z WITH (NOLOCK)
        LEFT JOIN TAMIA.Cliente C WITH (NOLOCK) ON C.iIdZona = Z.iIdZona AND C.bDeleted = 0
        WHERE Z.iIdEmpresa = @iIdEmpresa AND Z.bDeleted = 0
        GROUP BY Z.iIdZona, Z.vchDescripcion;

        -- Último pedido global de cada cliente para mostrar estado comercial real
        ;WITH UltPed AS
        (
            SELECT
                P.iIdCliente,
                P.iIdPedido,
                P.dtFechaNegocio,
                P.mTotal,
                ROW_NUMBER() OVER (PARTITION BY P.iIdCliente ORDER BY P.dtFechaNegocio DESC, P.iIdPedido DESC) AS rn
            FROM TAMIA.Pedido P WITH (NOLOCK)
            WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
              AND P.vchEstatusOperativo <> 'CANCELLED'
              AND P.vchTipoVenta IN ('PRESALE', 'ROUTESALE')
        )
        SELECT iIdCliente, iIdPedido AS iIdUltimoPedido, dtFechaNegocio AS dtUltimoPedido, mTotal AS mUltimoPedido
        INTO #UltimoPedidoCli
        FROM UltPed WHERE rn = 1;

        IF @dtFechaJornada IS NOT NULL AND @dtFechaJornada > '1900-01-01'
        BEGIN
            /* ----------------------------------------------------------------
               MODO REPLAY: Recorrido cronológico exacto ejecutado en @dtFechaJornada
            ---------------------------------------------------------------- */
            ;WITH ParadasDia AS
            (
                SELECT
                    V.iIdCliente,
                    MIN(V.dtInicioUtc) AS dtPrimerInicioUtc,
                    MAX(ISNULL(NULLIF(V.dtFinUtc, '1900-01-01'), V.dtInicioUtc)) AS dtUltimoFinUtc,
                    SUM(V.iMinutosDuracion) AS iMinutos,
                    MAX(ISNULL(RV.vchDescripcion, 'Visita registrada')) AS vchResultado
                FROM TAMIA.Visita V WITH (NOLOCK)
                INNER JOIN TAMIA.Cliente C WITH (NOLOCK) ON C.iIdCliente = V.iIdCliente
                LEFT JOIN TAMIA.ResultadoVisita RV WITH (NOLOCK) ON RV.iIdResultadoVisita = V.iIdResultadoVisita
                WHERE V.iIdEmpresa = @iIdEmpresa AND V.bDeleted = 0
                  AND V.iIdUsuario = @iIdUsuario
                  AND V.dtFechaNegocio = @dtFechaJornada
                  AND (@iIdZona = 0 OR C.iIdZona = @iIdZona)
                  AND C.vchCodigo NOT LIKE 'HandyProbe%'
                GROUP BY V.iIdCliente
            ),
            PedidosDia AS
            (
                SELECT
                    P.iIdCliente,
                    SUM(P.mTotal) AS mVentaDia,
                    MAX(P.iIdPedido) AS iIdPedidoDia
                FROM TAMIA.Pedido P WITH (NOLOCK)
                WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
                  AND P.vchEstatusOperativo <> 'CANCELLED'
                  AND P.vchTipoVenta IN ('PRESALE', 'ROUTESALE')
                  AND P.iIdUsuario = @iIdUsuario
                  AND P.dtFechaNegocio = @dtFechaJornada
                GROUP BY P.iIdCliente
            )
            INSERT INTO #Result
            (
                iOrden, iIdCliente, vchCodigoCliente, vchCliente, vchEncargado, vchTelefono,
                vchGiro, iIdZona, vchZona, vchColorZona, vchDireccion,
                bTieneGps, dcLatitud, dcLongitud,
                vchHorarioHabitual, vchFrecuencia,
                dtUltimoPedido, mUltimoPedido, iIdUltimoPedido, iDiasSinCompra,
                vchEstadoCliente, vchResultadoVisita, iMinutosEstancia
            )
            SELECT
                ROW_NUMBER() OVER (ORDER BY PD.dtPrimerInicioUtc ASC, PD.iIdCliente ASC) AS iOrden,
                C.iIdCliente,
                C.vchCodigo,
                C.vchDescripcion,
                C.vchOwner,
                C.vchTelefono,
                COALESCE(
                    NULLIF(LTRIM(RTRIM(CS.vchGiro)), ''),
                    NULLIF(LTRIM(RTRIM(CC.vchDescripcion)), ''),
                    CASE
                        WHEN C.vchDescripcion LIKE '%GORDITA%' OR C.vchDescripcion LIKE '%TAQ%' OR C.vchDescripcion LIKE '%LONCH%' OR C.vchDescripcion LIKE '%BARBACOA%' OR C.vchDescripcion LIKE '%BURR%' OR C.vchDescripcion LIKE '%BIRRIA%' OR C.vchDescripcion LIKE '%CENAD%' OR C.vchDescripcion LIKE '%COMEDOR%' OR C.vchDescripcion LIKE '%FONDA%' THEN 'Alimentos / Taquería'
                        WHEN C.vchDescripcion LIKE '%MISC%' OR C.vchDescripcion LIKE '%ABARR%' OR C.vchDescripcion LIKE '%TIEND%' OR C.vchDescripcion LIKE '%SUPER%' OR C.vchDescripcion LIKE '%MINI%' OR C.vchDescripcion LIKE '%SIX%' OR C.vchDescripcion LIKE '%DEPOSITO%' THEN 'Abarrotes / Miscelánea'
                        WHEN C.vchDescripcion LIKE '%COBAED%' OR C.vchDescripcion LIKE '%ESCUELA%' OR C.vchDescripcion LIKE '%CBT%' OR C.vchDescripcion LIKE '%SECUND%' OR C.vchDescripcion LIKE '%PREPA%' OR C.vchDescripcion LIKE '%TEC%' THEN 'Escuela / Institución'
                        ELSE 'Comercio general'
                    END
                ) AS vchGiro,
                C.iIdZona,
                ISNULL(ZC.vchZona, 'Sin zona'),
                ISNULL(ZC.vchColorZona, '#F27A1A'),
                LTRIM(RTRIM(CONCAT(
                    C.vchDireccion,
                    CASE WHEN LEN(LTRIM(RTRIM(C.vchColonia))) > 0 THEN CONCAT(', ', C.vchColonia) ELSE '' END,
                    CASE WHEN LEN(LTRIM(RTRIM(C.vchCiudad))) > 0 THEN CONCAT(' · ', C.vchCiudad) ELSE '' END
                ))),
                CASE WHEN C.dcLatitud <> 0 AND C.dcLongitud <> 0 THEN 1 ELSE 0 END,
                C.dcLatitud,
                C.dcLongitud,
                CONCAT(
                    CONVERT(VARCHAR(5), DATEADD(HOUR, -6, PD.dtPrimerInicioUtc), 108),
                    CASE WHEN PD.iMinutos > 0 THEN CONCAT(' (', PD.iMinutos, ' min)') ELSE '' END
                ),
                CASE WHEN ISNULL(PED.mVentaDia, 0) > 0 THEN CONCAT('Compró $', FORMAT(PED.mVentaDia, 'N0')) ELSE PD.vchResultado END,
                ISNULL(CASE WHEN PED.iIdPedidoDia IS NOT NULL THEN @dtFechaJornada ELSE UP.dtUltimoPedido END, '1900-01-01'),
                ISNULL(CASE WHEN PED.mVentaDia IS NOT NULL THEN PED.mVentaDia ELSE UP.mUltimoPedido END, 0),
                ISNULL(CASE WHEN PED.iIdPedidoDia IS NOT NULL THEN PED.iIdPedidoDia ELSE UP.iIdUltimoPedido END, 0),
                CASE WHEN UP.dtUltimoPedido IS NULL THEN 999 ELSE DATEDIFF(DAY, UP.dtUltimoPedido, @dtRef) END,
                CASE WHEN ISNULL(PED.mVentaDia, 0) > 0 THEN 'Con venta' ELSE 'Sin venta' END,
                PD.vchResultado,
                PD.iMinutos
            FROM ParadasDia PD
            INNER JOIN TAMIA.Cliente C WITH (NOLOCK) ON C.iIdCliente = PD.iIdCliente
            LEFT JOIN PedidosDia PED ON PED.iIdCliente = C.iIdCliente
            LEFT JOIN #UltimoPedidoCli UP ON UP.iIdCliente = C.iIdCliente
            LEFT JOIN #ZColor ZC ON ZC.iIdZona = C.iIdZona
            LEFT JOIN TAMIA.ClienteSegmento CS WITH (NOLOCK) ON CS.iIdCliente = C.iIdCliente
            LEFT JOIN TAMIA.CategoriaCliente CC WITH (NOLOCK) ON CC.iIdCategoriaCliente = C.iIdCategoriaCliente
            ORDER BY PD.dtPrimerInicioUtc ASC, PD.iIdCliente ASC;
        END
        ELSE
        BEGIN
            /* ----------------------------------------------------------------
               MODO RUTA HABITUAL: Orden sugerido por MEDIANA de hora local
            ---------------------------------------------------------------- */
            IF NOT EXISTS (
                SELECT 1
                FROM TAMIA.Visita V WITH (NOLOCK)
                INNER JOIN TAMIA.Cliente C WITH (NOLOCK) ON C.iIdCliente = V.iIdCliente
                WHERE V.iIdEmpresa = @iIdEmpresa AND V.bDeleted = 0
                  AND V.iIdUsuario = @iIdUsuario
                  AND V.dtFechaNegocio >= @dtVentana60
                  AND (@iIdZona = 0 OR C.iIdZona = @iIdZona)
                  AND (@iDiaSemana = 0 OR (((DATEDIFF(DAY, '19000101', V.dtFechaNegocio) % 7) + 7) % 7) + 1 = @iDiaSemana)
            )
            BEGIN
                SET @dtVentana60 = '2000-01-01';
            END

            ;WITH VisitasVentana AS
            (
                SELECT
                    V.iIdCliente,
                    V.dtFechaNegocio,
                    (((DATEDIFF(DAY, '19000101', V.dtFechaNegocio) % 7) + 7) % 7) + 1 AS iDia,
                    DATEPART(HOUR, DATEADD(HOUR, -6, V.dtInicioUtc)) * 60
                        + DATEPART(MINUTE, DATEADD(HOUR, -6, V.dtInicioUtc)) AS iMinutoDiaLocal,
                    V.iMinutosDuracion
                FROM TAMIA.Visita V WITH (NOLOCK)
                INNER JOIN TAMIA.Cliente C WITH (NOLOCK) ON C.iIdCliente = V.iIdCliente
                WHERE V.iIdEmpresa = @iIdEmpresa AND V.bDeleted = 0
                  AND V.iIdUsuario = @iIdUsuario
                  AND V.dtFechaNegocio >= @dtVentana60
                  AND C.bDeleted = 0 AND C.bEnabled = 1
                  AND C.vchCodigo NOT LIKE 'HandyProbe%' AND C.vchDescripcion NOT LIKE '%HandyProbe%'
                  AND (@iIdZona = 0 OR C.iIdZona = @iIdZona)
                  AND (@iDiaSemana = 0 OR (((DATEDIFF(DAY, '19000101', V.dtFechaNegocio) % 7) + 7) % 7) + 1 = @iDiaSemana)
            ),
            MedianaPorCliente AS
            (
                SELECT DISTINCT
                    iIdCliente,
                    CAST(PERCENTILE_CONT(0.5) WITHIN GROUP (ORDER BY iMinutoDiaLocal) OVER (PARTITION BY iIdCliente) AS INT) AS iMinutoMediana,
                    CAST(PERCENTILE_CONT(0.5) WITHIN GROUP (ORDER BY iDia) OVER (PARTITION BY iIdCliente) AS INT) AS iDiaMediana,
                    COUNT(1) OVER (PARTITION BY iIdCliente) AS iVisitasEnRuta,
                    AVG(iMinutosDuracion) OVER (PARTITION BY iIdCliente) AS iMinutosProm
                FROM VisitasVentana
            )
            INSERT INTO #Result
            (
                iOrden, iIdCliente, vchCodigoCliente, vchCliente, vchEncargado, vchTelefono,
                vchGiro, iIdZona, vchZona, vchColorZona, vchDireccion,
                bTieneGps, dcLatitud, dcLongitud,
                vchHorarioHabitual, vchFrecuencia,
                dtUltimoPedido, mUltimoPedido, iIdUltimoPedido, iDiasSinCompra,
                vchEstadoCliente, vchResultadoVisita, iMinutosEstancia
            )
            SELECT
                ROW_NUMBER() OVER (
                    ORDER BY
                        CASE WHEN @iDiaSemana = 0 THEN MPC.iDiaMediana ELSE 0 END ASC,
                        MPC.iMinutoMediana ASC,
                        C.vchDescripcion ASC
                ) AS iOrden,
                C.iIdCliente,
                C.vchCodigo,
                C.vchDescripcion,
                C.vchOwner,
                C.vchTelefono,
                COALESCE(
                    NULLIF(LTRIM(RTRIM(CS.vchGiro)), ''),
                    NULLIF(LTRIM(RTRIM(CC.vchDescripcion)), ''),
                    CASE
                        WHEN C.vchDescripcion LIKE '%GORDITA%' OR C.vchDescripcion LIKE '%TAQ%' OR C.vchDescripcion LIKE '%LONCH%' OR C.vchDescripcion LIKE '%BARBACOA%' OR C.vchDescripcion LIKE '%BURR%' OR C.vchDescripcion LIKE '%BIRRIA%' OR C.vchDescripcion LIKE '%CENAD%' OR C.vchDescripcion LIKE '%COMEDOR%' OR C.vchDescripcion LIKE '%FONDA%' THEN 'Alimentos / Taquería'
                        WHEN C.vchDescripcion LIKE '%MISC%' OR C.vchDescripcion LIKE '%ABARR%' OR C.vchDescripcion LIKE '%TIEND%' OR C.vchDescripcion LIKE '%SUPER%' OR C.vchDescripcion LIKE '%MINI%' OR C.vchDescripcion LIKE '%SIX%' OR C.vchDescripcion LIKE '%DEPOSITO%' THEN 'Abarrotes / Miscelánea'
                        WHEN C.vchDescripcion LIKE '%COBAED%' OR C.vchDescripcion LIKE '%ESCUELA%' OR C.vchDescripcion LIKE '%CBT%' OR C.vchDescripcion LIKE '%SECUND%' OR C.vchDescripcion LIKE '%PREPA%' OR C.vchDescripcion LIKE '%TEC%' THEN 'Escuela / Institución'
                        ELSE 'Comercio general'
                    END
                ) AS vchGiro,
                C.iIdZona,
                ISNULL(ZC.vchZona, 'Sin zona'),
                ISNULL(ZC.vchColorZona, '#F27A1A'),
                LTRIM(RTRIM(CONCAT(
                    C.vchDireccion,
                    CASE WHEN LEN(LTRIM(RTRIM(C.vchColonia))) > 0 THEN CONCAT(', ', C.vchColonia) ELSE '' END,
                    CASE WHEN LEN(LTRIM(RTRIM(C.vchCiudad))) > 0 THEN CONCAT(' · ', C.vchCiudad) ELSE '' END
                ))),
                CASE WHEN C.dcLatitud <> 0 AND C.dcLongitud <> 0 THEN 1 ELSE 0 END,
                C.dcLatitud,
                C.dcLongitud,
                CONCAT(
                    '~',
                    RIGHT(CONCAT('0', MPC.iMinutoMediana / 60), 2),
                    ':',
                    RIGHT(CONCAT('0', MPC.iMinutoMediana % 60), 2)
                ) AS vchHorarioHabitual,
                CASE
                    WHEN MPC.iVisitasEnRuta >= 10 THEN '2+ veces/sem'
                    WHEN MPC.iVisitasEnRuta >= 5  THEN 'Semanal'
                    WHEN MPC.iVisitasEnRuta >= 3  THEN 'Quincenal'
                    ELSE CONCAT(MPC.iVisitasEnRuta, ' visitas (60d)')
                END AS vchFrecuencia,
                ISNULL(UP.dtUltimoPedido, '1900-01-01'),
                ISNULL(UP.mUltimoPedido, 0),
                ISNULL(UP.iIdUltimoPedido, 0),
                CASE WHEN UP.dtUltimoPedido IS NULL THEN 999 ELSE DATEDIFF(DAY, UP.dtUltimoPedido, @dtRef) END,
                CASE
                    WHEN UP.dtUltimoPedido IS NULL THEN 'Sin compras'
                    WHEN DATEDIFF(DAY, UP.dtUltimoPedido, @dtRef) <= 10 THEN 'Activo'
                    WHEN DATEDIFF(DAY, UP.dtUltimoPedido, @dtRef) <= 21 THEN 'Por surtir'
                    ELSE 'En riesgo'
                END AS vchEstadoCliente,
                CHOOSE(MPC.iDiaMediana, 'Lunes', 'Martes', 'Miércoles', 'Jueves', 'Viernes', 'Sábado', 'Domingo'),
                ISNULL(MPC.iMinutosProm, 0)
            FROM MedianaPorCliente MPC
            INNER JOIN TAMIA.Cliente C WITH (NOLOCK) ON C.iIdCliente = MPC.iIdCliente
            LEFT JOIN #UltimoPedidoCli UP ON UP.iIdCliente = C.iIdCliente
            LEFT JOIN #ZColor ZC ON ZC.iIdZona = C.iIdZona
            LEFT JOIN TAMIA.ClienteSegmento CS WITH (NOLOCK) ON CS.iIdCliente = C.iIdCliente
            LEFT JOIN TAMIA.CategoriaCliente CC WITH (NOLOCK) ON CC.iIdCategoriaCliente = C.iIdCategoriaCliente
            ORDER BY iOrden ASC;
        END

    END TRY
    BEGIN CATCH
        DELETE FROM #Result;
        INSERT INTO #Result (bResult, vchMessage)
        VALUES (0, CONCAT(ERROR_PROCEDURE(), ': ', ERROR_MESSAGE()));
    END CATCH;

    SELECT * FROM #Result;
    DROP TABLE #Result;
END
GO

/* ============================================================================
   5. TAMIA.spGetDistribuidorCartera
   Propósito: Tabla completa, buscable y filtrable de TODOS los clientes
              asignados al distribuidor (con o sin visitas en el periodo,
              con o sin GPS), mostrando compras del periodo, días sin compra
              y estado de coordenadas GPS.
============================================================================ */
IF OBJECT_ID(N'TAMIA.spGetDistribuidorCartera') IS NULL
    EXEC(N'CREATE PROCEDURE TAMIA.spGetDistribuidorCartera AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAMIA.spGetDistribuidorCartera
(
    @iIdEmpresa     INT = 1,
    @iIdUsuario     INT,
    @dtFechaInicio  DATE,
    @dtFechaFin     DATE,
    @iIdZona        INT = 0,
    @vchBusqueda    VARCHAR(120) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    CREATE TABLE #Result
    (
        bResult                 BIT DEFAULT (1),
        vchMessage              VARCHAR(500) DEFAULT (''),
        iIdCliente              INT DEFAULT (0),
        vchCodigo               VARCHAR(60) DEFAULT (''),
        vchCliente              VARCHAR(200) DEFAULT (''),
        vchEncargado            VARCHAR(150) DEFAULT (''),
        vchTelefono             VARCHAR(40) DEFAULT (''),
        vchDireccion            VARCHAR(350) DEFAULT (''),
        iIdZona                 INT DEFAULT (0),
        vchZona                 VARCHAR(150) DEFAULT (''),
        vchColorZona            VARCHAR(20) DEFAULT ('#F27A1A'),
        vchDiasHabituales       VARCHAR(80) DEFAULT (''),
        vchGiro                 VARCHAR(100) DEFAULT (''),
        mTotalCompradoPeriodo   MONEY DEFAULT (0),
        dcLitrosPeriodo         DECIMAL(18,2) DEFAULT (0),
        dcUnidadesPeriodo       DECIMAL(18,2) DEFAULT (0),
        iPedidosPeriodo         INT DEFAULT (0),
        dtUltimaCompra          DATE DEFAULT ('1900-01-01'),
        mUltimoPedido           MONEY DEFAULT (0),
        iIdUltimoPedido         INT DEFAULT (0),
        iDiasSinCompra          INT DEFAULT (0),
        vchEstadoCliente        VARCHAR(40) DEFAULT (''),
        bTieneGps               BIT DEFAULT (0),
        dcLatitud               DECIMAL(9,6) DEFAULT (0),
        dcLongitud              DECIMAL(9,6) DEFAULT (0),
        bCompartido             BIT DEFAULT (0)
    );

    BEGIN TRY
        IF @iIdEmpresa <= 0 SET @iIdEmpresa = 1;
        IF ISNULL(@iIdUsuario, 0) <= 0
        BEGIN
            INSERT INTO #Result (bResult, vchMessage) VALUES (0, 'Debe seleccionar un distribuidor.');
            SELECT * FROM #Result; DROP TABLE #Result; RETURN;
        END

        DECLARE @busq VARCHAR(120) = NULLIF(LTRIM(RTRIM(@vchBusqueda)), '');
        DECLARE @dtRef DATE = ISNULL(
            (SELECT MAX(dtFechaNegocio) FROM TAMIA.Visita WITH (NOLOCK) WHERE iIdEmpresa = @iIdEmpresa AND bDeleted = 0),
            CAST(GETDATE() AS DATE)
        );
        DECLARE @dtReciente45 DATE = DATEADD(DAY, -45, @dtRef);
        DECLARE @dtReciente60 DATE = DATEADD(DAY, -60, @dtRef);

        SELECT
            Z.iIdZona,
            Z.vchDescripcion AS vchZona,
            ISNULL(
                NULLIF(MAX(CASE WHEN ISJSON(C.nvchJsonRaw) = 1 THEN JSON_VALUE(C.nvchJsonRaw, '$.zone.color') END), ''),
                '#F27A1A'
            ) AS vchColorZona
        INTO #ZC
        FROM TAMIA.Zona Z WITH (NOLOCK)
        LEFT JOIN TAMIA.Cliente C WITH (NOLOCK) ON C.iIdZona = Z.iIdZona AND C.bDeleted = 0
        WHERE Z.iIdEmpresa = @iIdEmpresa AND Z.bDeleted = 0
        GROUP BY Z.iIdZona, Z.vchDescripcion;

        -- Titularidad reciente + detección de clientes compartidos
        SELECT
            E.iIdCliente, C.iIdZona, E.iIdUsuario,
            SUM(CASE WHEN E.dtFecha >= @dtReciente45 THEN 1 ELSE 0 END) AS iActReciente,
            COUNT(1) AS iActHist,
            MAX(E.dtFecha) AS dtUltima
        INTO #IntCar
        FROM
        (
            SELECT iIdCliente, iIdUsuario, dtFechaNegocio AS dtFecha
            FROM TAMIA.Visita WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND bDeleted = 0 AND iIdCliente > 0 AND iIdUsuario > 0
            UNION ALL
            SELECT iIdCliente, iIdUsuario, dtFechaNegocio AS dtFecha
            FROM TAMIA.Pedido WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND bDeleted = 0 AND vchEstatusOperativo <> 'CANCELLED'
              AND iIdCliente > 0 AND iIdUsuario > 0
        ) E
        INNER JOIN TAMIA.Cliente C WITH (NOLOCK) ON C.iIdCliente = E.iIdCliente
        WHERE C.iIdEmpresa = @iIdEmpresa AND C.bDeleted = 0 AND C.bEnabled = 1
          AND C.vchCodigo NOT LIKE 'HandyProbe%' AND C.vchDescripcion NOT LIKE '%HandyProbe%'
        GROUP BY E.iIdCliente, C.iIdZona, E.iIdUsuario;

        ;WITH ZRk AS
        (
            SELECT iIdZona, iIdUsuario,
                   ROW_NUMBER() OVER (PARTITION BY iIdZona ORDER BY SUM(iActReciente) DESC, SUM(iActHist) DESC, MAX(dtUltima) DESC, iIdUsuario ASC) AS rn
            FROM #IntCar WHERE iIdZona > 0 GROUP BY iIdZona, iIdUsuario
        )
        SELECT iIdZona, iIdUsuario INTO #TZC FROM ZRk WHERE rn = 1;

        ;WITH CRk AS
        (
            SELECT iIdCliente, iIdUsuario,
                   ROW_NUMBER() OVER (PARTITION BY iIdCliente ORDER BY iActReciente DESC, dtUltima DESC, iIdUsuario ASC) AS rn,
                   COUNT(1) OVER (PARTITION BY iIdCliente) AS iVendedoresRec
            FROM #IntCar WHERE iActReciente > 0
        ),
        CHk AS
        (
            SELECT iIdCliente, iIdUsuario,
                   ROW_NUMBER() OVER (PARTITION BY iIdCliente ORDER BY iActHist DESC, dtUltima DESC, iIdUsuario ASC) AS rn
            FROM #IntCar
        )
        SELECT
            C.iIdCliente,
            COALESCE(CRk.iIdUsuario, TZC.iIdUsuario, CHk.iIdUsuario, 1) AS iIdTitular,
            CASE WHEN ISNULL(CRk.iVendedoresRec, 0) > 1 THEN 1 ELSE 0 END AS bCompartido
        INTO #Titulares
        FROM TAMIA.Cliente C WITH (NOLOCK)
        LEFT JOIN CRk ON CRk.iIdCliente = C.iIdCliente AND CRk.rn = 1
        LEFT JOIN #TZC TZC ON TZC.iIdZona = C.iIdZona
        LEFT JOIN CHk ON CHk.iIdCliente = C.iIdCliente AND CHk.rn = 1
        WHERE C.iIdEmpresa = @iIdEmpresa AND C.bDeleted = 0 AND C.bEnabled = 1
          AND C.vchCodigo NOT LIKE 'HandyProbe%' AND C.vchDescripcion NOT LIKE '%HandyProbe%';

        -- Días habituales de visita por cliente en últimos 60 días
        ;WITH DiasCli AS
        (
            SELECT DISTINCT
                V.iIdCliente,
                (((DATEDIFF(DAY, '19000101', V.dtFechaNegocio) % 7) + 7) % 7) + 1 AS iDia
            FROM TAMIA.Visita V WITH (NOLOCK)
            WHERE V.iIdEmpresa = @iIdEmpresa AND V.bDeleted = 0
              AND V.iIdUsuario = @iIdUsuario
              AND V.dtFechaNegocio >= @dtReciente60
        )
        SELECT
            iIdCliente,
            STRING_AGG(CHOOSE(iDia, 'Lun', 'Mar', 'Mié', 'Jue', 'Vie', 'Sáb', 'Dom'), ', ')
                WITHIN GROUP (ORDER BY iDia) AS vchDiasHabituales
        INTO #DiasTexto
        FROM DiasCli
        GROUP BY iIdCliente;

        -- Compras en el periodo seleccionado (hechas con este distribuidor o globales de su cartera)
        SELECT
            P.iIdCliente,
            SUM(P.mTotal) AS mVentaPeriodo,
            COUNT(1) AS iPedidosPeriodo
        INTO #VentasCliPer
        FROM TAMIA.Pedido P WITH (NOLOCK)
        WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
          AND P.vchEstatusOperativo <> 'CANCELLED'
          AND P.vchTipoVenta IN ('PRESALE', 'ROUTESALE')
          AND P.iIdUsuario = @iIdUsuario
          AND P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
        GROUP BY P.iIdCliente;

        SELECT
            P.iIdCliente,
            CAST(SUM(CASE WHEN PD.bDevolucion = 0 THEN PD.dcCantidad ELSE 0 END) AS DECIMAL(18,2)) AS dcUnidadesPeriodo,
            CAST(SUM(CASE WHEN PD.bDevolucion = 0 THEN PD.dcCantidad * ISNULL(NULLIF(PA.dcLitrosPorUnidad, 0), 1.0) ELSE 0 END) AS DECIMAL(18,2)) AS dcLitrosPeriodo
        INTO #VolCliPer
        FROM TAMIA.Pedido P WITH (NOLOCK)
        INNER JOIN TAMIA.PedidoDetalle PD WITH (NOLOCK) ON PD.iIdPedido = P.iIdPedido
        LEFT JOIN TAMIA.ProductoAtributo PA WITH (NOLOCK) ON PA.iIdProducto = PD.iIdProducto
        WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
          AND P.vchEstatusOperativo <> 'CANCELLED'
          AND P.vchTipoVenta IN ('PRESALE', 'ROUTESALE')
          AND P.iIdUsuario = @iIdUsuario
          AND P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
        GROUP BY P.iIdCliente;

        ;WITH UltPed AS
        (
            SELECT
                P.iIdCliente, P.iIdPedido, P.dtFechaNegocio, P.mTotal,
                ROW_NUMBER() OVER (PARTITION BY P.iIdCliente ORDER BY P.dtFechaNegocio DESC, P.iIdPedido DESC) AS rn
            FROM TAMIA.Pedido P WITH (NOLOCK)
            WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
              AND P.vchEstatusOperativo <> 'CANCELLED'
              AND P.vchTipoVenta IN ('PRESALE', 'ROUTESALE')
        )
        SELECT iIdCliente, iIdPedido AS iIdUltimoPedido, dtFechaNegocio AS dtUltimaCompra, mTotal AS mUltimoPedido
        INTO #UltCompra
        FROM UltPed WHERE rn = 1;

        INSERT INTO #Result
        (
            iIdCliente, vchCodigo, vchCliente, vchEncargado, vchTelefono, vchDireccion,
            iIdZona, vchZona, vchColorZona, vchDiasHabituales, vchGiro,
            mTotalCompradoPeriodo, dcLitrosPeriodo, dcUnidadesPeriodo, iPedidosPeriodo,
            dtUltimaCompra, mUltimoPedido, iIdUltimoPedido, iDiasSinCompra,
            vchEstadoCliente, bTieneGps, dcLatitud, dcLongitud, bCompartido
        )
        SELECT
            C.iIdCliente,
            C.vchCodigo,
            C.vchDescripcion,
            C.vchOwner,
            C.vchTelefono,
            LTRIM(RTRIM(CONCAT(
                C.vchDireccion,
                CASE WHEN LEN(LTRIM(RTRIM(C.vchColonia))) > 0 THEN CONCAT(', ', C.vchColonia) ELSE '' END,
                CASE WHEN LEN(LTRIM(RTRIM(C.vchCiudad))) > 0 THEN CONCAT(' · ', C.vchCiudad) ELSE '' END
            ))),
            C.iIdZona,
            ISNULL(ZC.vchZona, 'Sin zona'),
            ISNULL(ZC.vchColorZona, '#F27A1A'),
            ISNULL(DT.vchDiasHabituales, 'Por asignar'),
            COALESCE(
                NULLIF(LTRIM(RTRIM(CS.vchGiro)), ''),
                NULLIF(LTRIM(RTRIM(CC.vchDescripcion)), ''),
                CASE
                    WHEN C.vchDescripcion LIKE '%GORDITA%' OR C.vchDescripcion LIKE '%TAQ%' OR C.vchDescripcion LIKE '%LONCH%' OR C.vchDescripcion LIKE '%BARBACOA%' OR C.vchDescripcion LIKE '%BURR%' OR C.vchDescripcion LIKE '%BIRRIA%' OR C.vchDescripcion LIKE '%CENAD%' OR C.vchDescripcion LIKE '%COMEDOR%' OR C.vchDescripcion LIKE '%FONDA%' THEN 'Alimentos / Taquería'
                    WHEN C.vchDescripcion LIKE '%MISC%' OR C.vchDescripcion LIKE '%ABARR%' OR C.vchDescripcion LIKE '%TIEND%' OR C.vchDescripcion LIKE '%SUPER%' OR C.vchDescripcion LIKE '%MINI%' OR C.vchDescripcion LIKE '%SIX%' OR C.vchDescripcion LIKE '%DEPOSITO%' THEN 'Abarrotes / Miscelánea'
                    WHEN C.vchDescripcion LIKE '%COBAED%' OR C.vchDescripcion LIKE '%ESCUELA%' OR C.vchDescripcion LIKE '%CBT%' OR C.vchDescripcion LIKE '%SECUND%' OR C.vchDescripcion LIKE '%PREPA%' OR C.vchDescripcion LIKE '%TEC%' THEN 'Escuela / Institución'
                    ELSE 'Comercio general'
                END
            ) AS vchGiro,
            ISNULL(VCP.mVentaPeriodo, 0),
            ISNULL(VOL.dcLitrosPeriodo, 0),
            ISNULL(VOL.dcUnidadesPeriodo, 0),
            ISNULL(VCP.iPedidosPeriodo, 0),
            ISNULL(UC.dtUltimaCompra, '1900-01-01'),
            ISNULL(UC.mUltimoPedido, 0),
            ISNULL(UC.iIdUltimoPedido, 0),
            CASE WHEN UC.dtUltimaCompra IS NULL THEN 999 ELSE DATEDIFF(DAY, UC.dtUltimaCompra, @dtRef) END,
            CASE
                WHEN UC.dtUltimaCompra IS NULL THEN 'Sin compras'
                WHEN DATEDIFF(DAY, UC.dtUltimaCompra, @dtRef) <= 10 THEN 'Activo'
                WHEN DATEDIFF(DAY, UC.dtUltimaCompra, @dtRef) <= 21 THEN 'Por surtir'
                ELSE 'En riesgo'
            END,
            CASE WHEN C.dcLatitud <> 0 AND C.dcLongitud <> 0 THEN 1 ELSE 0 END,
            C.dcLatitud,
            C.dcLongitud,
            CAST(T.bCompartido AS BIT)
        FROM #Titulares T
        INNER JOIN TAMIA.Cliente C WITH (NOLOCK) ON C.iIdCliente = T.iIdCliente
        LEFT JOIN #ZC ZC ON ZC.iIdZona = C.iIdZona
        LEFT JOIN #DiasTexto DT ON DT.iIdCliente = C.iIdCliente
        LEFT JOIN #VentasCliPer VCP ON VCP.iIdCliente = C.iIdCliente
        LEFT JOIN #VolCliPer VOL ON VOL.iIdCliente = C.iIdCliente
        LEFT JOIN #UltCompra UC ON UC.iIdCliente = C.iIdCliente
        LEFT JOIN TAMIA.ClienteSegmento CS WITH (NOLOCK) ON CS.iIdCliente = C.iIdCliente
        LEFT JOIN TAMIA.CategoriaCliente CC WITH (NOLOCK) ON CC.iIdCategoriaCliente = C.iIdCategoriaCliente
        WHERE (T.iIdTitular = @iIdUsuario OR VCP.iIdCliente IS NOT NULL)
          AND (@iIdZona = 0 OR C.iIdZona = @iIdZona)
          AND (
              @busq IS NULL
              OR C.vchDescripcion LIKE '%' + @busq + '%'
              OR C.vchCodigo LIKE '%' + @busq + '%'
              OR C.vchOwner LIKE '%' + @busq + '%'
              OR C.vchDireccion LIKE '%' + @busq + '%'
              OR ISNULL(ZC.vchZona, '') LIKE '%' + @busq + '%'
          )
        ORDER BY ISNULL(VCP.mVentaPeriodo, 0) DESC, C.vchDescripcion ASC;

    END TRY
    BEGIN CATCH
        DELETE FROM #Result;
        INSERT INTO #Result (bResult, vchMessage)
        VALUES (0, CONCAT(ERROR_PROCEDURE(), ': ', ERROR_MESSAGE()));
    END CATCH;

    SELECT * FROM #Result;
    DROP TABLE #Result;
END
GO
