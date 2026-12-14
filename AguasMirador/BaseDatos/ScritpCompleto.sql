/*
================================================================================
  AguasMirador — ScritpCompleto (índice Engrama)
  Ubicación canónica de scripts: /database/

  Orden de ejecución (obligatorio):
    1. ../../database/01_schema_y_sps_iniciales.sql   → esquema TAMIA + tablas
    2. ../../database/02_indices_tvp_y_sps.sql        → índices, DT*, SPs dashboard/IA
    3. ../../database/03_handy_sync_upserts.sql       → SPs upsert sync Handy + Cfg API key

  Si los objetos están en el typo TAIMA (o AMIA):
    0. ../../database/14_migrate_TAIMA_to_TAMIA.sql  → transfer a TAMIA (conserva datos)
    luego re-ejecutar 02 → 13.

  Tras primer sync fallido (0 leídos) o al habilitar format=json:
    6. ../../database/06_handy_reset_cursors_y_atributo.sql

  Tras sync con tipos en español (Venta en ruta / Preventa):
    7. ../../database/07_fix_tipoventa_dashboard.sql

  KPIs unidades / sin ceros estructurales:
    13. ../../database/13_dashboard_unidades_y_kpis.sql

  Módulo Distribuidores y Rutas (saneamiento litros 1/2L + 4 SPs operativos):
    21. ../../database/21_distribuidores_y_rutas.sql

  Documentación: ../../database/README_BD.md
================================================================================
*/

PRINT N'Ejecutar en orden: 01 → 02 → 03 (database/). Esquema oficial: TAMIA.';
PRINT N'Si venís de TAIMA (typo): 14_migrate_TAIMA_to_TAMIA.sql luego 02→13.';
PRINT N'Reset sync: 06. Fix tipoventa: 07. Unidades/KPIs: 13. Ver database/README_BD.md.';
GO


/*
================================================================================
  AguasMirador — Módulo "Clientes" (Galería y Expediente Comercial)
  Archivo: database/22_modulo_clientes.sql
  Esquema: TAMIA (SQL Server 2022 / compatibility_level = 160)
  Fecha: 2026-12-14
  Propósito:
    1. TAMIA.spGetClientesGaleria      -> Galería/lista paginada de los 429+ clientes,
                                          filtros (repartidor, zona, día visita, giro,
                                          tendencia), conteos resumen y catálogos vivos.
    2. TAMIA.spGetClienteExpediente    -> Ficha comercial, logística (repartidor titular
                                          y compartido, matriz L..D de visita, efectividad
                                          y motivos), KPIs y ciclo promedio de recompra.
    3. TAMIA.spGetClienteEvolucionYMix -> Serie temporal (DIA | SEMANA | MES), comparativa
                                          vs. periodo previo sin falsos ceros y detector
                                          de cambios en sabores/presentaciones.
    4. TAMIA.spGetClienteHistorial     -> Preferencia histórica de sabores/presentaciones,
                                          historial cronológico de pedidos y visitas sin venta.
    5. TAMIA.spSaveClienteGiro         -> Upsert de giro comercial en TAMIA.ClienteSegmento
                                          (inmune a sobrescrituras de Sincronizar Handy).
================================================================================
*/

SET NOCOUNT ON;
GO

/* ============================================================================
   1. TAMIA.spGetClientesGaleria
   Propósito: Directorio paginado y filtrable de clientes con tendencia de compra,
              repartidor titular/compartido, días habituales de visita, última
              compra, ciclo de recompra, conteos resumen y catálogos de filtros.
============================================================================ */
IF OBJECT_ID(N'TAMIA.spGetClientesGaleria') IS NULL
    EXEC(N'CREATE PROCEDURE TAMIA.spGetClientesGaleria AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAMIA.spGetClientesGaleria
(
    @iIdEmpresa     INT = 1,
    @dtFechaInicio  DATE,
    @dtFechaFin     DATE,
    @vchBusqueda    VARCHAR(150) = NULL,
    @iIdVendedor    INT = 0,
    @iIdZona        INT = 0,
    @iDiaSemana     INT = 0,            -- 0 = Todos, 1 = Lunes .. 7 = Domingo
    @vchGiro        VARCHAR(80) = NULL, -- NULL/'TODOS', 'SIN_GIRO', o nombre exacto del giro
    @vchTendencia   VARCHAR(30) = NULL, -- NULL/'TODOS', 'CRECIMIENTO', 'ESTABLE', 'BAJANDO', 'RIESGO', 'NUEVO', 'SIN_COMPRAS'
    @vchOrden       VARCHAR(30) = 'VENTA_DESC',
    @iOffset        INT = 0,
    @iPageSize      INT = 24
)
AS
BEGIN
    SET NOCOUNT ON;

    CREATE TABLE #Result
    (
        bResult                 BIT DEFAULT (1),
        vchMessage              VARCHAR(500) DEFAULT (''),
        vchTipoRegistro         VARCHAR(25) DEFAULT (''), -- RESUMEN | FILTRO_VENDEDOR | FILTRO_ZONA | FILTRO_GIRO | CLIENTE
        iIdCliente              INT DEFAULT (0),
        biIdHandy               BIGINT DEFAULT (0),
        vchCodigo               VARCHAR(50) DEFAULT (''),
        vchNombre               VARCHAR(200) DEFAULT (''),
        vchContacto             VARCHAR(150) DEFAULT (''),
        vchTelefono             VARCHAR(40) DEFAULT (''),
        vchDireccion            VARCHAR(350) DEFAULT (''),
        vchCiudad               VARCHAR(100) DEFAULT (''),
        iIdZona                 INT DEFAULT (0),
        vchZona                 VARCHAR(150) DEFAULT (''),
        vchGiro                 VARCHAR(100) DEFAULT (''),
        bTieneGiroManual        BIT DEFAULT (0),
        dcLatitud               DECIMAL(9,6) DEFAULT (0),
        dcLongitud              DECIMAL(9,6) DEFAULT (0),
        bTieneGps               BIT DEFAULT (0),
        iIdVendedorTitular      INT DEFAULT (0),
        vchVendedorTitular      VARCHAR(150) DEFAULT (''),
        bClienteCompartido      BIT DEFAULT (0),
        vchDiasVisita           VARCHAR(80) DEFAULT (''),
        iMascaraDias            INT DEFAULT (0),          -- Bitmask: 1=Lun, 2=Mar, 4=Mié, 8=Jue, 16=Vie, 32=Sáb, 64=Dom
        mVentaPeriodo           MONEY DEFAULT (0),
        mVentaAnterior          MONEY DEFAULT (0),
        dcLitrosPeriodo         DECIMAL(18,2) DEFAULT (0),
        dcUnidadesPeriodo       DECIMAL(18,2) DEFAULT (0),
        iPedidosPeriodo         INT DEFAULT (0),
        bTienePeriodoPrevio     BIT DEFAULT (0),
        dcVariacionPct          DECIMAL(9,2) DEFAULT (0),
        vchTendenciaClave       VARCHAR(25) DEFAULT (''),
        vchTendenciaEtiqueta    VARCHAR(60) DEFAULT (''),
        dtUltimaCompra          DATE DEFAULT ('1900-01-01'),
        mUltimaCompra           MONEY DEFAULT (0),
        iDiasSinComprar         INT DEFAULT (-1),
        iCicloRecompraDias      INT DEFAULT (0),
        -- Columnas agregadas para RESUMEN y catálogos de filtro
        iTotalFiltrado          INT DEFAULT (0),
        iTotalCatalogo          INT DEFAULT (0),
        iConteoCrecimiento      INT DEFAULT (0),
        iConteoEstables         INT DEFAULT (0),
        iConteoBajando          INT DEFAULT (0),
        iConteoRiesgo           INT DEFAULT (0),
        iConteoNuevos           INT DEFAULT (0),
        iConteoSinCompras       INT DEFAULT (0),
        iConteoSinGiro          INT DEFAULT (0)
    );

    BEGIN TRY
        IF @iIdEmpresa <= 0 SET @iIdEmpresa = 1;
        IF ISNULL(@iOffset, 0) < 0 SET @iOffset = 0;
        IF ISNULL(@iPageSize, 0) <= 0 SET @iPageSize = 24;
        IF @iPageSize > 200 SET @iPageSize = 200;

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

        DECLARE @busq VARCHAR(150) = NULLIF(LTRIM(RTRIM(@vchBusqueda)), '');
        DECLARE @giroFiltro VARCHAR(80) = NULLIF(LTRIM(RTRIM(@vchGiro)), '');
        IF UPPER(ISNULL(@giroFiltro, '')) = 'TODOS' SET @giroFiltro = NULL;

        DECLARE @tendFiltro VARCHAR(30) = UPPER(NULLIF(LTRIM(RTRIM(@vchTendencia)), ''));
        IF @tendFiltro = 'TODOS' SET @tendFiltro = NULL;

        DECLARE @orden VARCHAR(30) = UPPER(ISNULL(NULLIF(LTRIM(RTRIM(@vchOrden)), ''), 'VENTA_DESC'));

        DECLARE @dtRef DATE = ISNULL(
            (SELECT MAX(dtFechaNegocio) FROM TAMIA.Pedido WITH (NOLOCK) WHERE iIdEmpresa = @iIdEmpresa AND bDeleted = 0),
            CAST(GETDATE() AS DATE)
        );
        DECLARE @dtReciente45 DATE = DATEADD(DAY, -45, @dtRef);
        DECLARE @dtReciente60 DATE = DATEADD(DAY, -60, @dtRef);

        /* 1) Interacciones para determinar Repartidor Titular, Compartido y Días de Visita (1=Lun..7=Dom) */
        SELECT
            E.iIdCliente,
            E.iIdUsuario,
            E.dtFecha,
            (((DATEDIFF(DAY, '19000101', E.dtFecha) % 7) + 7) % 7) + 1 AS iDiaSemana
        INTO #EventosLogistica
        FROM
        (
            SELECT iIdCliente, iIdUsuario, dtFechaNegocio AS dtFecha
            FROM TAMIA.Visita WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND bDeleted = 0 AND iIdCliente > 0 AND iIdUsuario > 0
            UNION ALL
            SELECT iIdCliente, iIdUsuario, dtFechaNegocio AS dtFecha
            FROM TAMIA.Pedido WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND bDeleted = 0
              AND vchEstatusOperativo <> 'CANCELLED'
              AND vchTipoVenta IN ('PRESALE', 'ROUTESALE')
              AND iIdCliente > 0 AND iIdUsuario > 0
        ) E;

        ;WITH ConteoVend AS
        (
            SELECT
                iIdCliente,
                iIdUsuario,
                SUM(CASE WHEN dtFecha >= @dtReciente45 THEN 1 ELSE 0 END) AS iReciente,
                COUNT(1) AS iHist,
                MAX(dtFecha) AS dtUltima
            FROM #EventosLogistica
            GROUP BY iIdCliente, iIdUsuario
        ),
        RankedVend AS
        (
            SELECT
                iIdCliente,
                iIdUsuario,
                iReciente,
                ROW_NUMBER() OVER (
                    PARTITION BY iIdCliente
                    ORDER BY iReciente DESC, iHist DESC, dtUltima DESC, iIdUsuario ASC
                ) AS rn,
                COUNT(CASE WHEN iReciente > 0 THEN 1 END) OVER (PARTITION BY iIdCliente) AS iVendRecientes,
                COUNT(1) OVER (PARTITION BY iIdCliente) AS iVendHist
            FROM ConteoVend
        )
        SELECT
            iIdCliente,
            iIdUsuario AS iIdVendedorTitular,
            CAST(CASE WHEN iVendRecientes >= 2 OR (iVendRecientes = 0 AND iVendHist >= 2) THEN 1 ELSE 0 END AS BIT) AS bCompartido
        INTO #TitularCli
        FROM RankedVend
        WHERE rn = 1;

        /* Días habituales por cliente: >= 2 visitas en los últimos 60d, o top 2 días históricos */
        ;WITH DiasCli AS
        (
            SELECT
                iIdCliente,
                iDiaSemana,
                COUNT(DISTINCT CASE WHEN dtFecha >= @dtReciente60 THEN dtFecha END) AS iDias60,
                COUNT(DISTINCT dtFecha) AS iDiasHist,
                ROW_NUMBER() OVER (
                    PARTITION BY iIdCliente
                    ORDER BY COUNT(DISTINCT CASE WHEN dtFecha >= @dtReciente60 THEN dtFecha END) DESC,
                             COUNT(DISTINCT dtFecha) DESC,
                             iDiaSemana ASC
                ) AS rnDia
            FROM #EventosLogistica
            GROUP BY iIdCliente, iDiaSemana
        ),
        DiasElegidos AS
        (
            SELECT
                iIdCliente,
                iDiaSemana,
                CASE iDiaSemana
                    WHEN 1 THEN 'Lun' WHEN 2 THEN 'Mar' WHEN 3 THEN 'Mié'
                    WHEN 4 THEN 'Jue' WHEN 5 THEN 'Vie' WHEN 6 THEN 'Sáb'
                    ELSE 'Dom'
                END AS vchCorto,
                POWER(2, iDiaSemana - 1) AS iBit
            FROM DiasCli
            WHERE iDias60 >= 2 OR (iDias60 = 0 AND rnDia <= 2 AND iDiasHist >= 1)
        )
        SELECT
            iIdCliente,
            STRING_AGG(vchCorto, ', ') WITHIN GROUP (ORDER BY iDiaSemana) AS vchDiasVisita,
            SUM(DISTINCT iBit) AS iMascaraDias
        INTO #DiasHabituales
        FROM DiasElegidos
        GROUP BY iIdCliente;

        /* 2) Ventas del cliente: Periodo Actual, Periodo Anterior e Histórico Total */
        SELECT
            P.iIdCliente,
            SUM(CASE WHEN P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin THEN P.mTotal ELSE 0 END) AS mVentaActual,
            SUM(CASE WHEN P.dtFechaNegocio BETWEEN @dtPrevInicio AND @dtPrevFin THEN P.mTotal ELSE 0 END) AS mVentaAnterior,
            SUM(CASE WHEN P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin THEN 1 ELSE 0 END) AS iPedidosActual,
            COUNT(1) AS iPedidosHist,
            COUNT(DISTINCT P.dtFechaNegocio) AS iDiasCompraHist,
            MIN(P.dtFechaNegocio) AS dtPrimeraCompra,
            MAX(P.dtFechaNegocio) AS dtUltimaCompra
        INTO #PedResumen
        FROM TAMIA.Pedido P WITH (NOLOCK)
        WHERE P.iIdEmpresa = @iIdEmpresa
          AND P.bDeleted = 0
          AND P.vchEstatusOperativo <> 'CANCELLED'
          AND P.vchTipoVenta IN ('PRESALE', 'ROUTESALE')
          AND P.iIdCliente > 0
        GROUP BY P.iIdCliente;

        /* Monto de la última compra por cliente */
        ;WITH UltPed AS
        (
            SELECT
                P.iIdCliente,
                P.mTotal,
                ROW_NUMBER() OVER (PARTITION BY P.iIdCliente ORDER BY P.dtFechaNegocio DESC, P.iIdPedido DESC) AS rn
            FROM TAMIA.Pedido P WITH (NOLOCK)
            WHERE P.iIdEmpresa = @iIdEmpresa
              AND P.bDeleted = 0
              AND P.vchEstatusOperativo <> 'CANCELLED'
              AND P.vchTipoVenta IN ('PRESALE', 'ROUTESALE')
              AND P.iIdCliente > 0
        )
        SELECT iIdCliente, mTotal AS mUltimaCompra
        INTO #UltimaCompraMonto
        FROM UltPed
        WHERE rn = 1;

        /* Litros y unidades en el periodo actual */
        SELECT
            P.iIdCliente,
            SUM(CASE WHEN PD.bDevolucion = 0 THEN PD.dcCantidad ELSE 0 END) AS dcUnidadesActual,
            SUM(CASE WHEN PD.bDevolucion = 0 THEN PD.dcCantidad * ISNULL(PA.dcLitrosPorUnidad, 1.0) ELSE 0 END) AS dcLitrosActual
        INTO #VolActual
        FROM TAMIA.Pedido P WITH (NOLOCK)
        INNER JOIN TAMIA.PedidoDetalle PD WITH (NOLOCK) ON PD.iIdPedido = P.iIdPedido
        LEFT JOIN TAMIA.ProductoAtributo PA WITH (NOLOCK) ON PA.iIdProducto = PD.iIdProducto
        WHERE P.iIdEmpresa = @iIdEmpresa
          AND P.bDeleted = 0
          AND P.vchEstatusOperativo <> 'CANCELLED'
          AND P.vchTipoVenta IN ('PRESALE', 'ROUTESALE')
          AND P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
          AND P.iIdCliente > 0
        GROUP BY P.iIdCliente;

        /* 3) Tabla maestra enriquecida de los 429+ clientes */
        ;WITH Base AS
        (
            SELECT
                C.iIdCliente,
                C.biIdHandy,
                C.vchCodigo,
                ISNULL(NULLIF(LTRIM(RTRIM(C.vchDescripcion)), ''), CONCAT('Cliente #', C.iIdCliente)) AS vchNombre,
                COALESCE(
                    NULLIF(LTRIM(RTRIM(C.vchOwner)), ''),
                    CASE WHEN ISJSON(C.nvchJsonRaw) = 1 THEN NULLIF(LTRIM(RTRIM(JSON_VALUE(C.nvchJsonRaw, '$.comments'))), '') END,
                    ''
                ) AS vchContacto,
                ISNULL(LTRIM(RTRIM(C.vchTelefono)), '') AS vchTelefono,
                LTRIM(RTRIM(CONCAT(
                    C.vchDireccion,
                    CASE WHEN LEN(LTRIM(RTRIM(C.vchColonia))) > 0 THEN CONCAT(', ', LTRIM(RTRIM(C.vchColonia))) ELSE '' END
                ))) AS vchDireccion,
                ISNULL(LTRIM(RTRIM(C.vchCiudad)), '') AS vchCiudad,
                ISNULL(C.iIdZona, 0) AS iIdZona,
                ISNULL(NULLIF(LTRIM(RTRIM(Z.vchDescripcion)), ''), 'Sin zona') AS vchZona,
                COALESCE(
                    NULLIF(LTRIM(RTRIM(CS.vchGiro)), ''),
                    NULLIF(LTRIM(RTRIM(CC.vchDescripcion)), ''),
                    'Sin giro'
                ) AS vchGiro,
                CAST(CASE WHEN LEN(LTRIM(RTRIM(ISNULL(CS.vchGiro, '')))) > 0 THEN 1 ELSE 0 END AS BIT) AS bTieneGiroManual,
                ISNULL(C.dcLatitud, 0) AS dcLatitud,
                ISNULL(C.dcLongitud, 0) AS dcLongitud,
                CAST(CASE WHEN ISNULL(C.dcLatitud, 0) <> 0 AND ISNULL(C.dcLongitud, 0) <> 0 THEN 1 ELSE 0 END AS BIT) AS bTieneGps,
                ISNULL(TC.iIdVendedorTitular, 0) AS iIdVendedorTitular,
                ISNULL(NULLIF(LTRIM(RTRIM(U.vchNombre)), ''), 'Sin asignar') AS vchVendedorTitular,
                ISNULL(TC.bCompartido, 0) AS bClienteCompartido,
                ISNULL(DH.vchDiasVisita, 'Sin historial') AS vchDiasVisita,
                ISNULL(DH.iMascaraDias, 0) AS iMascaraDias,
                ISNULL(PR.mVentaActual, 0) AS mVentaPeriodo,
                ISNULL(PR.mVentaAnterior, 0) AS mVentaAnterior,
                CAST(ROUND(ISNULL(VA.dcLitrosActual, 0), 2) AS DECIMAL(18,2)) AS dcLitrosPeriodo,
                CAST(ROUND(ISNULL(VA.dcUnidadesActual, 0), 2) AS DECIMAL(18,2)) AS dcUnidadesPeriodo,
                ISNULL(PR.iPedidosActual, 0) AS iPedidosPeriodo,
                ISNULL(PR.iPedidosHist, 0) AS iPedidosHist,
                PR.dtPrimeraCompra,
                ISNULL(PR.dtUltimaCompra, '1900-01-01') AS dtUltimaCompra,
                ISNULL(UCM.mUltimaCompra, 0) AS mUltimaCompra,
                CASE WHEN PR.dtUltimaCompra IS NULL THEN -1 ELSE DATEDIFF(DAY, PR.dtUltimaCompra, @dtRef) END AS iDiasSinComprar,
                CASE
                    WHEN ISNULL(PR.iDiasCompraHist, 0) >= 2 AND DATEDIFF(DAY, PR.dtPrimeraCompra, PR.dtUltimaCompra) > 0
                    THEN CAST(ROUND(CAST(DATEDIFF(DAY, PR.dtPrimeraCompra, PR.dtUltimaCompra) AS FLOAT) / (PR.iDiasCompraHist - 1), 0) AS INT)
                    ELSE 0
                END AS iCicloRecompraDias
            FROM TAMIA.Cliente C WITH (NOLOCK)
            LEFT JOIN TAMIA.ClienteSegmento CS WITH (NOLOCK) ON CS.iIdCliente = C.iIdCliente
            LEFT JOIN TAMIA.CategoriaCliente CC WITH (NOLOCK) ON CC.iIdCategoriaCliente = C.iIdCategoriaCliente
            LEFT JOIN TAMIA.Zona Z WITH (NOLOCK) ON Z.iIdZona = C.iIdZona
            LEFT JOIN #TitularCli TC ON TC.iIdCliente = C.iIdCliente
            LEFT JOIN TAMIA.Usuario U WITH (NOLOCK) ON U.iIdUsuario = TC.iIdVendedorTitular
            LEFT JOIN #DiasHabituales DH ON DH.iIdCliente = C.iIdCliente
            LEFT JOIN #PedResumen PR ON PR.iIdCliente = C.iIdCliente
            LEFT JOIN #UltimaCompraMonto UCM ON UCM.iIdCliente = C.iIdCliente
            LEFT JOIN #VolActual VA ON VA.iIdCliente = C.iIdCliente
            WHERE C.iIdEmpresa = @iIdEmpresa
              AND C.bDeleted = 0
              AND C.bEnabled = 1
        )
        SELECT
            B.*,
            CAST(CASE WHEN B.mVentaAnterior > 0 AND (B.dtPrimeraCompra IS NULL OR B.dtPrimeraCompra < @dtFechaInicio) THEN 1 ELSE 0 END AS BIT) AS bTienePeriodoPrevio,
            CAST(
                CASE
                    WHEN B.mVentaAnterior > 0 AND (B.dtPrimeraCompra IS NULL OR B.dtPrimeraCompra < @dtFechaInicio)
                    THEN ROUND(((B.mVentaPeriodo - B.mVentaAnterior) / B.mVentaAnterior) * 100.0, 1)
                    ELSE 0
                END AS DECIMAL(9,2)
            ) AS dcVariacionPct,
            CASE
                WHEN B.iPedidosHist = 0 THEN 'SIN_COMPRAS'
                WHEN B.dtPrimeraCompra >= @dtFechaInicio THEN 'NUEVO'
                WHEN B.mVentaPeriodo = 0 AND B.iDiasSinComprar >= (CASE WHEN B.iCicloRecompraDias > 10 THEN B.iCicloRecompraDias * 2 ELSE 21 END) THEN 'RIESGO'
                WHEN B.mVentaAnterior = 0 AND B.mVentaPeriodo > 0 THEN 'CRECIMIENTO'
                WHEN B.mVentaAnterior > 0 AND (((B.mVentaPeriodo - B.mVentaAnterior) / B.mVentaAnterior) * 100.0) >= 10.0 THEN 'CRECIMIENTO'
                WHEN B.mVentaAnterior > 0 AND (((B.mVentaPeriodo - B.mVentaAnterior) / B.mVentaAnterior) * 100.0) <= -10.0 THEN
                    CASE
                        WHEN B.mVentaPeriodo = 0 AND B.iDiasSinComprar >= (CASE WHEN B.iCicloRecompraDias > 10 THEN B.iCicloRecompraDias * 2 ELSE 21 END)
                        THEN 'RIESGO'
                        ELSE 'BAJANDO'
                    END
                WHEN B.iDiasSinComprar >= (CASE WHEN B.iCicloRecompraDias > 15 THEN B.iCicloRecompraDias * 2 ELSE 30 END) THEN 'RIESGO'
                ELSE 'ESTABLE'
            END AS vchTendenciaClave
        INTO #Catalogo
        FROM Base B;

        /* 4) Catálogos vivos para los selectores de filtros (sobre el universo activo) */
        INSERT INTO #Result (vchTipoRegistro, iIdVendedorTitular, vchVendedorTitular, iTotalFiltrado)
        SELECT 'FILTRO_VENDEDOR', iIdVendedorTitular, vchVendedorTitular, COUNT(1)
        FROM #Catalogo
        WHERE iIdVendedorTitular > 0
        GROUP BY iIdVendedorTitular, vchVendedorTitular
        ORDER BY COUNT(1) DESC, vchVendedorTitular ASC;

        INSERT INTO #Result (vchTipoRegistro, iIdZona, vchZona, iTotalFiltrado)
        SELECT 'FILTRO_ZONA', iIdZona, vchZona, COUNT(1)
        FROM #Catalogo
        WHERE iIdZona > 0
        GROUP BY iIdZona, vchZona
        ORDER BY COUNT(1) DESC, vchZona ASC;

        INSERT INTO #Result (vchTipoRegistro, vchGiro, iTotalFiltrado)
        SELECT 'FILTRO_GIRO', vchGiro, COUNT(1)
        FROM #Catalogo
        GROUP BY vchGiro
        ORDER BY CASE WHEN vchGiro = 'Sin giro' THEN 1 ELSE 0 END ASC, COUNT(1) DESC, vchGiro ASC;

        /* 5) Universo pre-tendencia (aplica búsqueda, vendedor, zona, día y giro) para conteos de chips */
        SELECT
            C.*,
            CASE C.vchTendenciaClave
                WHEN 'CRECIMIENTO' THEN CASE WHEN C.mVentaAnterior = 0 AND C.mVentaPeriodo > 0 THEN 'Reactivado' ELSE 'En crecimiento' END
                WHEN 'ESTABLE'     THEN 'Estable'
                WHEN 'BAJANDO'     THEN 'Bajando consumo'
                WHEN 'RIESGO'      THEN CASE WHEN C.iDiasSinComprar >= 45 THEN 'Inactivo (45d+)' ELSE 'En riesgo' END
                WHEN 'NUEVO'       THEN 'Cliente nuevo'
                ELSE 'Sin compras'
            END AS vchTendenciaEtiqueta
        INTO #PreTendencia
        FROM #Catalogo C
        WHERE (@busq IS NULL
               OR C.vchNombre LIKE '%' + @busq + '%'
               OR C.vchContacto LIKE '%' + @busq + '%'
               OR C.vchCodigo LIKE '%' + @busq + '%'
               OR C.vchDireccion LIKE '%' + @busq + '%'
               OR C.vchCiudad LIKE '%' + @busq + '%'
               OR C.vchZona LIKE '%' + @busq + '%'
               OR C.vchTelefono LIKE '%' + @busq + '%')
          AND (@iIdVendedor <= 0
               OR C.iIdVendedorTitular = @iIdVendedor
               OR EXISTS (SELECT 1 FROM #EventosLogistica EL WHERE EL.iIdCliente = C.iIdCliente AND EL.iIdUsuario = @iIdVendedor AND EL.dtFecha >= @dtReciente60))
          AND (@iIdZona <= 0 OR C.iIdZona = @iIdZona)
          AND (@iDiaSemana <= 0 OR (C.iMascaraDias & POWER(2, @iDiaSemana - 1)) > 0)
          AND (@giroFiltro IS NULL
               OR (@giroFiltro = 'SIN_GIRO' AND C.vchGiro = 'Sin giro')
               OR (@giroFiltro <> 'SIN_GIRO' AND C.vchGiro = @giroFiltro));

        /* Filtrado final incluyendo el chip de tendencia */
        SELECT *
        INTO #Filtrado
        FROM #PreTendencia P
        WHERE (@tendFiltro IS NULL OR P.vchTendenciaClave = @tendFiltro);

        /* Fila RESUMEN con conteos vivos */
        INSERT INTO #Result
        (
            vchTipoRegistro,
            iTotalFiltrado,
            iTotalCatalogo,
            iConteoCrecimiento,
            iConteoEstables,
            iConteoBajando,
            iConteoRiesgo,
            iConteoNuevos,
            iConteoSinCompras,
            iConteoSinGiro,
            mVentaPeriodo,
            dcLitrosPeriodo,
            dcUnidadesPeriodo,
            iPedidosPeriodo
        )
        SELECT
            'RESUMEN',
            (SELECT COUNT(1) FROM #Filtrado),
            (SELECT COUNT(1) FROM #PreTendencia),
            (SELECT COUNT(1) FROM #PreTendencia WHERE vchTendenciaClave = 'CRECIMIENTO'),
            (SELECT COUNT(1) FROM #PreTendencia WHERE vchTendenciaClave = 'ESTABLE'),
            (SELECT COUNT(1) FROM #PreTendencia WHERE vchTendenciaClave = 'BAJANDO'),
            (SELECT COUNT(1) FROM #PreTendencia WHERE vchTendenciaClave = 'RIESGO'),
            (SELECT COUNT(1) FROM #PreTendencia WHERE vchTendenciaClave = 'NUEVO'),
            (SELECT COUNT(1) FROM #PreTendencia WHERE vchTendenciaClave = 'SIN_COMPRAS'),
            (SELECT COUNT(1) FROM #Catalogo WHERE vchGiro = 'Sin giro'),
            ISNULL((SELECT SUM(mVentaPeriodo) FROM #Filtrado), 0),
            ISNULL((SELECT SUM(dcLitrosPeriodo) FROM #Filtrado), 0),
            ISNULL((SELECT SUM(dcUnidadesPeriodo) FROM #Filtrado), 0),
            ISNULL((SELECT SUM(iPedidosPeriodo) FROM #Filtrado), 0);

        /* 6) Página de clientes ordenada dinámicamente */
        INSERT INTO #Result
        (
            vchTipoRegistro,
            iIdCliente, biIdHandy, vchCodigo, vchNombre, vchContacto, vchTelefono,
            vchDireccion, vchCiudad, iIdZona, vchZona, vchGiro, bTieneGiroManual,
            dcLatitud, dcLongitud, bTieneGps,
            iIdVendedorTitular, vchVendedorTitular, bClienteCompartido,
            vchDiasVisita, iMascaraDias,
            mVentaPeriodo, mVentaAnterior, dcLitrosPeriodo, dcUnidadesPeriodo, iPedidosPeriodo,
            bTienePeriodoPrevio, dcVariacionPct, vchTendenciaClave, vchTendenciaEtiqueta,
            dtUltimaCompra, mUltimaCompra, iDiasSinComprar, iCicloRecompraDias
        )
        SELECT
            'CLIENTE',
            F.iIdCliente, F.biIdHandy, F.vchCodigo, F.vchNombre, F.vchContacto, F.vchTelefono,
            F.vchDireccion, F.vchCiudad, F.iIdZona, F.vchZona, F.vchGiro, F.bTieneGiroManual,
            F.dcLatitud, F.dcLongitud, F.bTieneGps,
            F.iIdVendedorTitular, F.vchVendedorTitular, F.bClienteCompartido,
            F.vchDiasVisita, F.iMascaraDias,
            F.mVentaPeriodo, F.mVentaAnterior, F.dcLitrosPeriodo, F.dcUnidadesPeriodo, F.iPedidosPeriodo,
            F.bTienePeriodoPrevio, F.dcVariacionPct, F.vchTendenciaClave, F.vchTendenciaEtiqueta,
            F.dtUltimaCompra, F.mUltimaCompra, F.iDiasSinComprar, F.iCicloRecompraDias
        FROM #Filtrado F
        ORDER BY
            CASE WHEN @orden = 'NOMBRE_ASC'      THEN F.vchNombre END ASC,
            CASE WHEN @orden = 'ULTIMA_COMPRA'   THEN F.dtUltimaCompra END DESC,
            CASE WHEN @orden = 'DIAS_SIN_COMPRA' THEN F.iDiasSinComprar END DESC,
            CASE WHEN @orden = 'VARIACION_DESC'  THEN CASE WHEN F.bTienePeriodoPrevio = 1 THEN F.dcVariacionPct ELSE -99999 END END DESC,
            CASE WHEN @orden = 'VARIACION_ASC'   THEN CASE WHEN F.bTienePeriodoPrevio = 1 THEN F.dcVariacionPct ELSE 99999 END END ASC,
            CASE WHEN @orden = 'VENTA_DESC'      THEN F.mVentaPeriodo END DESC,
            F.mVentaPeriodo DESC,
            F.vchNombre ASC
        OFFSET @iOffset ROWS FETCH NEXT @iPageSize ROWS ONLY;

        DROP TABLE #Filtrado;
        DROP TABLE #PreTendencia;
        DROP TABLE #Catalogo;
        DROP TABLE #VolActual;
        DROP TABLE #UltimaCompraMonto;
        DROP TABLE #PedResumen;
        DROP TABLE #DiasHabituales;
        DROP TABLE #TitularCli;
        DROP TABLE #EventosLogistica;
    END TRY
    BEGIN CATCH
        INSERT INTO #Result (bResult, vchMessage)
        VALUES (0, CONCAT('spGetClientesGaleria: ', ERROR_MESSAGE(), ' (línea ', ERROR_LINE(), ')'));
    END CATCH;

    SELECT * FROM #Result;
    DROP TABLE #Result;
END
GO


/* ============================================================================
   2. TAMIA.spGetClienteExpediente
   Propósito: Ficha integral del cliente, logística de atención (repartidor titular,
              otros repartidores, matriz de días L..D, efectividad de visitas y
              motivos de no venta), ubicación GPS y resumen histórico/periodo.
============================================================================ */
IF OBJECT_ID(N'TAMIA.spGetClienteExpediente') IS NULL
    EXEC(N'CREATE PROCEDURE TAMIA.spGetClienteExpediente AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAMIA.spGetClienteExpediente
(
    @iIdEmpresa     INT = 1,
    @iIdCliente     INT,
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
        vchTipoRegistro             VARCHAR(25) DEFAULT (''), -- FICHA | DIA_SEMANA | MOTIVO_VISITA | GIRO_CATALOGO
        -- Datos generales del cliente
        iIdCliente                  INT DEFAULT (0),
        biIdHandy                   BIGINT DEFAULT (0),
        vchCodigo                   VARCHAR(50) DEFAULT (''),
        vchNombre                   VARCHAR(200) DEFAULT (''),
        vchContacto                 VARCHAR(150) DEFAULT (''),
        vchComentariosHandy         VARCHAR(300) DEFAULT (''),
        vchTelefono                 VARCHAR(40) DEFAULT (''),
        vchEmail                    VARCHAR(120) DEFAULT (''),
        vchRfc                      VARCHAR(20) DEFAULT (''),
        vchDireccion                VARCHAR(350) DEFAULT (''),
        vchColonia                  VARCHAR(100) DEFAULT (''),
        vchCiudad                   VARCHAR(100) DEFAULT (''),
        vchCodigoPostal             VARCHAR(15) DEFAULT (''),
        iIdZona                     INT DEFAULT (0),
        vchZona                     VARCHAR(150) DEFAULT (''),
        vchGiro                     VARCHAR(100) DEFAULT (''),
        bTieneGiroManual            BIT DEFAULT (0),
        dcLatitud                   DECIMAL(9,6) DEFAULT (0),
        dcLongitud                  DECIMAL(9,6) DEFAULT (0),
        bTieneGps                   BIT DEFAULT (0),
        mLimiteCredito              MONEY DEFAULT (0),
        iDiasCredito                INT DEFAULT (0),
        mSaldo                      MONEY DEFAULT (0),
        dtAltaEfectiva              DATE DEFAULT ('1900-01-01'),
        -- Logística de atención
        iIdVendedorTitular          INT DEFAULT (0),
        vchVendedorTitular          VARCHAR(150) DEFAULT (''),
        bClienteCompartido          BIT DEFAULT (0),
        vchOtrosVendedores          VARCHAR(300) DEFAULT (''),
        vchDiasVisita               VARCHAR(80) DEFAULT (''),
        iVisitasTotalesHist         INT DEFAULT (0),
        iVisitasConVentaHist        INT DEFAULT (0),
        iVisitasSinVentaHist        INT DEFAULT (0),
        dcEfectividadVisitasHistPct DECIMAL(9,2) DEFAULT (0),
        dtUltimaVisita              DATE DEFAULT ('1900-01-01'),
        iDiasDesdeUltimaVisita      INT DEFAULT (-1),
        -- KPIs de compra y tendencia
        mVentaPeriodo               MONEY DEFAULT (0),
        mVentaAnterior              MONEY DEFAULT (0),
        bTienePeriodoPrevio         BIT DEFAULT (0),
        dcVariacionPct              DECIMAL(9,2) DEFAULT (0),
        vchTendenciaClave           VARCHAR(25) DEFAULT (''),
        vchTendenciaEtiqueta        VARCHAR(60) DEFAULT (''),
        dcLitrosPeriodo             DECIMAL(18,2) DEFAULT (0),
        dcUnidadesPeriodo           DECIMAL(18,2) DEFAULT (0),
        iPedidosPeriodo             INT DEFAULT (0),
        mTicketPromedio             MONEY DEFAULT (0),
        dtPrimeraCompraHist         DATE DEFAULT ('1900-01-01'),
        dtUltimaCompraHist          DATE DEFAULT ('1900-01-01'),
        mUltimaCompraHist           MONEY DEFAULT (0),
        iDiasSinComprar             INT DEFAULT (-1),
        iCicloRecompraDias          INT DEFAULT (0),
        mVentaHistoricaTotal        MONEY DEFAULT (0),
        dcLitrosHistoricosTotal     DECIMAL(18,2) DEFAULT (0),
        iPedidosHistoricosTotal     INT DEFAULT (0),
        -- Columnas de detalle para DIA_SEMANA / MOTIVO_VISITA / GIRO_CATALOGO
        iDiaSemana                  INT DEFAULT (0),
        vchEtiqueta                 VARCHAR(150) DEFAULT (''),
        vchSecundario               VARCHAR(150) DEFAULT (''),
        iConteo                     INT DEFAULT (0),
        iConteoReciente             INT DEFAULT (0),
        dcPorcentaje                DECIMAL(9,2) DEFAULT (0),
        bFlag                       BIT DEFAULT (0)
    );

    BEGIN TRY
        IF @iIdEmpresa <= 0 SET @iIdEmpresa = 1;

        IF NOT EXISTS (SELECT 1 FROM TAMIA.Cliente WITH (NOLOCK) WHERE iIdCliente = @iIdCliente AND iIdEmpresa = @iIdEmpresa AND bDeleted = 0)
        BEGIN
            INSERT INTO #Result (bResult, vchMessage) VALUES (0, 'El cliente solicitado no existe o está inactivo.');
            SELECT * FROM #Result;
            DROP TABLE #Result;
            RETURN;
        END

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
            (SELECT MAX(dtFechaNegocio) FROM TAMIA.Pedido WITH (NOLOCK) WHERE iIdEmpresa = @iIdEmpresa AND bDeleted = 0),
            CAST(GETDATE() AS DATE)
        );
        DECLARE @dtReciente45 DATE = DATEADD(DAY, -45, @dtRef);
        DECLARE @dtReciente60 DATE = DATEADD(DAY, -60, @dtRef);

        /* Eventos del cliente (visitas y pedidos) */
        SELECT
            E.iIdUsuario,
            E.dtFecha,
            (((DATEDIFF(DAY, '19000101', E.dtFecha) % 7) + 7) % 7) + 1 AS iDiaSemana
        INTO #EvCli
        FROM
        (
            SELECT iIdUsuario, dtFechaNegocio AS dtFecha
            FROM TAMIA.Visita WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND bDeleted = 0 AND iIdCliente = @iIdCliente AND iIdUsuario > 0
            UNION ALL
            SELECT iIdUsuario, dtFechaNegocio AS dtFecha
            FROM TAMIA.Pedido WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND bDeleted = 0 AND vchEstatusOperativo <> 'CANCELLED'
              AND vchTipoVenta IN ('PRESALE', 'ROUTESALE') AND iIdCliente = @iIdCliente AND iIdUsuario > 0
        ) E;

        /* Vendedor titular y secundarios */
        DECLARE @iIdVendTitular INT = 0, @vchVendTitular VARCHAR(150) = 'Sin asignar', @bCompartido BIT = 0, @vchOtrosVend VARCHAR(300) = '';

        ;WITH VendRank AS
        (
            SELECT
                EV.iIdUsuario,
                ISNULL(U.vchNombre, CONCAT('Usuario #', EV.iIdUsuario)) AS vchNombre,
                SUM(CASE WHEN EV.dtFecha >= @dtReciente45 THEN 1 ELSE 0 END) AS iRec,
                COUNT(1) AS iHist,
                MAX(EV.dtFecha) AS dtUlt,
                ROW_NUMBER() OVER (
                    ORDER BY SUM(CASE WHEN EV.dtFecha >= @dtReciente45 THEN 1 ELSE 0 END) DESC,
                             COUNT(1) DESC,
                             MAX(EV.dtFecha) DESC,
                             EV.iIdUsuario ASC
                ) AS rn
            FROM #EvCli EV
            LEFT JOIN TAMIA.Usuario U WITH (NOLOCK) ON U.iIdUsuario = EV.iIdUsuario
            GROUP BY EV.iIdUsuario, U.vchNombre
        )
        SELECT * INTO #VendCli FROM VendRank;

        SELECT TOP 1 @iIdVendTitular = iIdUsuario, @vchVendTitular = vchNombre FROM #VendCli WHERE rn = 1;

        IF (SELECT COUNT(1) FROM #VendCli WHERE iRec > 0) >= 2
           OR ((SELECT COUNT(1) FROM #VendCli WHERE iRec > 0) = 0 AND (SELECT COUNT(1) FROM #VendCli) >= 2)
        BEGIN
            SET @bCompartido = 1;
        END

        SELECT @vchOtrosVend = ISNULL(STRING_AGG(vchNombre, ', ') WITHIN GROUP (ORDER BY rn), '')
        FROM #VendCli
        WHERE rn > 1;

        /* Matriz L..D (1=Lun .. 7=Dom) */
        ;WITH DiasCatalogo AS
        (
            SELECT 1 AS iDia, 'Lunes' AS vchDia, 'Lun' AS vchCorto UNION ALL
            SELECT 2, 'Martes', 'Mar' UNION ALL
            SELECT 3, 'Miércoles', 'Mié' UNION ALL
            SELECT 4, 'Jueves', 'Jue' UNION ALL
            SELECT 5, 'Viernes', 'Vie' UNION ALL
            SELECT 6, 'Sábado', 'Sáb' UNION ALL
            SELECT 7, 'Domingo', 'Dom'
        ),
        ConteoDias AS
        (
            SELECT
                DC.iDia,
                DC.vchDia,
                DC.vchCorto,
                COUNT(DISTINCT CASE WHEN EV.dtFecha >= @dtReciente60 THEN EV.dtFecha END) AS iDias60,
                COUNT(DISTINCT EV.dtFecha) AS iDiasHist
            FROM DiasCatalogo DC
            LEFT JOIN #EvCli EV ON EV.iDiaSemana = DC.iDia
            GROUP BY DC.iDia, DC.vchDia, DC.vchCorto
        ),
        RankedDias AS
        (
            SELECT
                CD.*,
                ROW_NUMBER() OVER (ORDER BY CD.iDias60 DESC, CD.iDiasHist DESC, CD.iDia ASC) AS rnDia
            FROM ConteoDias CD
        )
        SELECT
            iDia, vchDia, vchCorto, iDias60, iDiasHist,
            CAST(CASE WHEN iDias60 >= 2 OR ((SELECT MAX(iDias60) FROM ConteoDias) < 2 AND rnDia <= 2 AND iDiasHist >= 1) THEN 1 ELSE 0 END AS BIT) AS bHabitual
        INTO #MatrizDias
        FROM RankedDias;

        DECLARE @vchDiasVisita VARCHAR(80) = ISNULL(
            (SELECT STRING_AGG(vchCorto, ', ') WITHIN GROUP (ORDER BY iDia) FROM #MatrizDias WHERE bHabitual = 1),
            'Sin historial'
        );

        /* Métricas de Visita */
        DECLARE @iVisTot INT = 0, @iVisConVenta INT = 0, @iVisSinVenta INT = 0, @dtUltVis DATE = '1900-01-01';
        SELECT
            @iVisTot = COUNT(1),
            @iVisConVenta = ISNULL(SUM(CASE WHEN ISNULL(RV.bEfectivo, 0) = 1 THEN 1 ELSE 0 END), 0),
            @iVisSinVenta = ISNULL(SUM(CASE WHEN ISNULL(RV.bEfectivo, 0) = 0 THEN 1 ELSE 0 END), 0),
            @dtUltVis = ISNULL(MAX(V.dtFechaNegocio), '1900-01-01')
        FROM TAMIA.Visita V WITH (NOLOCK)
        LEFT JOIN TAMIA.ResultadoVisita RV WITH (NOLOCK) ON RV.iIdResultadoVisita = V.iIdResultadoVisita
        WHERE V.iIdEmpresa = @iIdEmpresa AND V.bDeleted = 0 AND V.iIdCliente = @iIdCliente;

        DECLARE @dcEfVisPct DECIMAL(9,2) = CASE WHEN @iVisTot = 0 THEN 0 ELSE CAST(ROUND((CAST(@iVisConVenta AS FLOAT) / @iVisTot) * 100.0, 1) AS DECIMAL(9,2)) END;
        DECLARE @iDiasUltVis INT = CASE WHEN @dtUltVis <= '1900-01-01' THEN -1 ELSE DATEDIFF(DAY, @dtUltVis, @dtRef) END;

        /* Métricas de Pedidos (Periodo, Previo e Histórico) */
        DECLARE
            @mVentaPer MONEY = 0, @mVentaPrev MONEY = 0, @mVentaHist MONEY = 0,
            @iPedPer INT = 0, @iPedHist INT = 0, @iDiasCompraHist INT = 0,
            @dtPrimCompra DATE = NULL, @dtUltCompra DATE = NULL, @mUltCompra MONEY = 0,
            @dcLitrosPer DECIMAL(18,2) = 0, @dcUdsPer DECIMAL(18,2) = 0, @dcLitrosHist DECIMAL(18,2) = 0;

        SELECT
            @mVentaPer = ISNULL(SUM(CASE WHEN dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin THEN mTotal ELSE 0 END), 0),
            @mVentaPrev = ISNULL(SUM(CASE WHEN dtFechaNegocio BETWEEN @dtPrevInicio AND @dtPrevFin THEN mTotal ELSE 0 END), 0),
            @mVentaHist = ISNULL(SUM(mTotal), 0),
            @iPedPer = ISNULL(SUM(CASE WHEN dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin THEN 1 ELSE 0 END), 0),
            @iPedHist = COUNT(1),
            @iDiasCompraHist = COUNT(DISTINCT dtFechaNegocio),
            @dtPrimCompra = MIN(dtFechaNegocio),
            @dtUltCompra = MAX(dtFechaNegocio)
        FROM TAMIA.Pedido WITH (NOLOCK)
        WHERE iIdEmpresa = @iIdEmpresa AND bDeleted = 0
          AND vchEstatusOperativo <> 'CANCELLED'
          AND vchTipoVenta IN ('PRESALE', 'ROUTESALE')
          AND iIdCliente = @iIdCliente;

        SELECT TOP 1 @mUltCompra = mTotal
        FROM TAMIA.Pedido WITH (NOLOCK)
        WHERE iIdEmpresa = @iIdEmpresa AND bDeleted = 0
          AND vchEstatusOperativo <> 'CANCELLED'
          AND vchTipoVenta IN ('PRESALE', 'ROUTESALE')
          AND iIdCliente = @iIdCliente
        ORDER BY dtFechaNegocio DESC, iIdPedido DESC;

        SELECT
            @dcUdsPer = CAST(ROUND(ISNULL(SUM(CASE WHEN P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin AND PD.bDevolucion = 0 THEN PD.dcCantidad ELSE 0 END), 0), 2) AS DECIMAL(18,2)),
            @dcLitrosPer = CAST(ROUND(ISNULL(SUM(CASE WHEN P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin AND PD.bDevolucion = 0 THEN PD.dcCantidad * ISNULL(PA.dcLitrosPorUnidad, 1.0) ELSE 0 END), 0), 2) AS DECIMAL(18,2)),
            @dcLitrosHist = CAST(ROUND(ISNULL(SUM(CASE WHEN PD.bDevolucion = 0 THEN PD.dcCantidad * ISNULL(PA.dcLitrosPorUnidad, 1.0) ELSE 0 END), 0), 2) AS DECIMAL(18,2))
        FROM TAMIA.Pedido P WITH (NOLOCK)
        INNER JOIN TAMIA.PedidoDetalle PD WITH (NOLOCK) ON PD.iIdPedido = P.iIdPedido
        LEFT JOIN TAMIA.ProductoAtributo PA WITH (NOLOCK) ON PA.iIdProducto = PD.iIdProducto
        WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
          AND P.vchEstatusOperativo <> 'CANCELLED'
          AND P.vchTipoVenta IN ('PRESALE', 'ROUTESALE')
          AND P.iIdCliente = @iIdCliente;

        DECLARE @iDiasSinComp INT = CASE WHEN @dtUltCompra IS NULL THEN -1 ELSE DATEDIFF(DAY, @dtUltCompra, @dtRef) END;
        DECLARE @iCiclo INT = CASE
            WHEN @iDiasCompraHist >= 2 AND DATEDIFF(DAY, @dtPrimCompra, @dtUltCompra) > 0
            THEN CAST(ROUND(CAST(DATEDIFF(DAY, @dtPrimCompra, @dtUltCompra) AS FLOAT) / (@iDiasCompraHist - 1), 0) AS INT)
            ELSE 0
        END;

        DECLARE @bTienePrev BIT = CASE WHEN @mVentaPrev > 0 AND (@dtPrimCompra IS NULL OR @dtPrimCompra < @dtFechaInicio) THEN 1 ELSE 0 END;
        DECLARE @dcVarPct DECIMAL(9,2) = CASE WHEN @bTienePrev = 1 THEN CAST(ROUND(((@mVentaPer - @mVentaPrev) / @mVentaPrev) * 100.0, 1) AS DECIMAL(9,2)) ELSE 0 END;

        DECLARE @vchTendClave VARCHAR(25) =
            CASE
                WHEN @iPedHist = 0 THEN 'SIN_COMPRAS'
                WHEN @dtPrimCompra >= @dtFechaInicio THEN 'NUEVO'
                WHEN @mVentaPer = 0 AND @iDiasSinComp >= (CASE WHEN @iCiclo > 10 THEN @iCiclo * 2 ELSE 21 END) THEN 'RIESGO'
                WHEN @mVentaPrev = 0 AND @mVentaPer > 0 THEN 'CRECIMIENTO'
                WHEN @bTienePrev = 1 AND @dcVarPct >= 10.0 THEN 'CRECIMIENTO'
                WHEN @bTienePrev = 1 AND @dcVarPct <= -10.0 THEN
                    CASE WHEN @mVentaPer = 0 AND @iDiasSinComp >= (CASE WHEN @iCiclo > 10 THEN @iCiclo * 2 ELSE 21 END) THEN 'RIESGO' ELSE 'BAJANDO' END
                WHEN @iDiasSinComp >= (CASE WHEN @iCiclo > 15 THEN @iCiclo * 2 ELSE 30 END) THEN 'RIESGO'
                ELSE 'ESTABLE'
            END;

        DECLARE @vchTendEtiq VARCHAR(60) =
            CASE @vchTendClave
                WHEN 'CRECIMIENTO' THEN CASE WHEN @mVentaPrev = 0 AND @mVentaPer > 0 THEN 'Reactivado en el periodo' ELSE 'En crecimiento' END
                WHEN 'ESTABLE'     THEN 'Consumo estable'
                WHEN 'BAJANDO'     THEN 'Bajando consumo'
                WHEN 'RIESGO'      THEN CASE WHEN @iDiasSinComp >= 45 THEN 'Inactivo (45d+)' ELSE 'En riesgo de pérdida' END
                WHEN 'NUEVO'       THEN 'Cliente nuevo (sin periodo previo)'
                ELSE 'Prospecto / Sin compras'
            END;

        /* 1) Fila FICHA */
        INSERT INTO #Result
        (
            vchTipoRegistro,
            iIdCliente, biIdHandy, vchCodigo, vchNombre, vchContacto, vchComentariosHandy,
            vchTelefono, vchEmail, vchRfc, vchDireccion, vchColonia, vchCiudad, vchCodigoPostal,
            iIdZona, vchZona, vchGiro, bTieneGiroManual,
            dcLatitud, dcLongitud, bTieneGps,
            mLimiteCredito, iDiasCredito, mSaldo, dtAltaEfectiva,
            iIdVendedorTitular, vchVendedorTitular, bClienteCompartido, vchOtrosVendedores, vchDiasVisita,
            iVisitasTotalesHist, iVisitasConVentaHist, iVisitasSinVentaHist, dcEfectividadVisitasHistPct,
            dtUltimaVisita, iDiasDesdeUltimaVisita,
            mVentaPeriodo, mVentaAnterior, bTienePeriodoPrevio, dcVariacionPct, vchTendenciaClave, vchTendenciaEtiqueta,
            dcLitrosPeriodo, dcUnidadesPeriodo, iPedidosPeriodo, mTicketPromedio,
            dtPrimeraCompraHist, dtUltimaCompraHist, mUltimaCompraHist, iDiasSinComprar, iCicloRecompraDias,
            mVentaHistoricaTotal, dcLitrosHistoricosTotal, iPedidosHistoricosTotal
        )
        SELECT
            'FICHA',
            C.iIdCliente, C.biIdHandy, C.vchCodigo,
            ISNULL(NULLIF(LTRIM(RTRIM(C.vchDescripcion)), ''), CONCAT('Cliente #', C.iIdCliente)),
            ISNULL(LTRIM(RTRIM(C.vchOwner)), ''),
            CASE WHEN ISJSON(C.nvchJsonRaw) = 1 THEN ISNULL(LTRIM(RTRIM(JSON_VALUE(C.nvchJsonRaw, '$.comments'))), '') ELSE '' END,
            ISNULL(LTRIM(RTRIM(C.vchTelefono)), ''),
            ISNULL(LTRIM(RTRIM(C.vchEmail)), ''),
            ISNULL(LTRIM(RTRIM(C.vchRfc)), ''),
            ISNULL(LTRIM(RTRIM(C.vchDireccion)), ''),
            ISNULL(LTRIM(RTRIM(C.vchColonia)), ''),
            ISNULL(LTRIM(RTRIM(C.vchCiudad)), ''),
            ISNULL(LTRIM(RTRIM(C.vchCodigoPostal)), ''),
            ISNULL(C.iIdZona, 0),
            ISNULL(NULLIF(LTRIM(RTRIM(Z.vchDescripcion)), ''), 'Sin zona'),
            COALESCE(NULLIF(LTRIM(RTRIM(CS.vchGiro)), ''), NULLIF(LTRIM(RTRIM(CC.vchDescripcion)), ''), 'Sin giro'),
            CAST(CASE WHEN LEN(LTRIM(RTRIM(ISNULL(CS.vchGiro, '')))) > 0 THEN 1 ELSE 0 END AS BIT),
            ISNULL(C.dcLatitud, 0),
            ISNULL(C.dcLongitud, 0),
            CAST(CASE WHEN ISNULL(C.dcLatitud, 0) <> 0 AND ISNULL(C.dcLongitud, 0) <> 0 THEN 1 ELSE 0 END AS BIT),
            ISNULL(C.mLimiteCredito, 0),
            ISNULL(C.iDiasCredito, 0),
            ISNULL(C.mSaldo, 0),
            CASE
                WHEN C.dtAltaUtc > '1900-01-01' THEN CAST(C.dtAltaUtc AS DATE)
                WHEN @dtPrimCompra IS NOT NULL THEN @dtPrimCompra
                ELSE '1900-01-01'
            END,
            @iIdVendTitular, @vchVendTitular, @bCompartido, @vchOtrosVend, @vchDiasVisita,
            @iVisTot, @iVisConVenta, @iVisSinVenta, @dcEfVisPct,
            @dtUltVis, @iDiasUltVis,
            @mVentaPer, @mVentaPrev, @bTienePrev, @dcVarPct, @vchTendClave, @vchTendEtiq,
            @dcLitrosPer, @dcUdsPer, @iPedPer,
            CASE WHEN @iPedPer = 0 THEN 0 ELSE @mVentaPer / @iPedPer END,
            ISNULL(@dtPrimCompra, '1900-01-01'),
            ISNULL(@dtUltCompra, '1900-01-01'),
            @mUltCompra, @iDiasSinComp, @iCiclo,
            @mVentaHist, @dcLitrosHist, @iPedHist
        FROM TAMIA.Cliente C WITH (NOLOCK)
        LEFT JOIN TAMIA.ClienteSegmento CS WITH (NOLOCK) ON CS.iIdCliente = C.iIdCliente
        LEFT JOIN TAMIA.CategoriaCliente CC WITH (NOLOCK) ON CC.iIdCategoriaCliente = C.iIdCategoriaCliente
        LEFT JOIN TAMIA.Zona Z WITH (NOLOCK) ON Z.iIdZona = C.iIdZona
        WHERE C.iIdCliente = @iIdCliente;

        /* 2) Filas DIA_SEMANA (Lunes a Domingo) */
        DECLARE @iTotEvDias INT = ISNULL((SELECT SUM(iDiasHist) FROM #MatrizDias), 0);

        INSERT INTO #Result
        (
            vchTipoRegistro, iDiaSemana, vchEtiqueta, vchSecundario,
            iConteo, iConteoReciente, dcPorcentaje, bFlag
        )
        SELECT
            'DIA_SEMANA',
            iDia,
            vchDia,
            vchCorto,
            iDiasHist,
            iDias60,
            CASE WHEN @iTotEvDias = 0 THEN 0 ELSE CAST(ROUND((CAST(iDiasHist AS FLOAT) / @iTotEvDias) * 100.0, 1) AS DECIMAL(9,2)) END,
            bHabitual
        FROM #MatrizDias
        ORDER BY iDia ASC;

        /* 3) Filas MOTIVO_VISITA (resultados de visita del cliente) */
        INSERT INTO #Result
        (
            vchTipoRegistro, vchEtiqueta, iConteo, dcPorcentaje, bFlag, dtUltimaVisita
        )
        SELECT
            'MOTIVO_VISITA',
            ISNULL(NULLIF(LTRIM(RTRIM(RV.vchDescripcion)), ''), 'Sin resultado especificado'),
            COUNT(1),
            CASE WHEN @iVisTot = 0 THEN 0 ELSE CAST(ROUND((CAST(COUNT(1) AS FLOAT) / @iVisTot) * 100.0, 1) AS DECIMAL(9,2)) END,
            CAST(ISNULL(RV.bEfectivo, 0) AS BIT),
            ISNULL(MAX(V.dtFechaNegocio), '1900-01-01')
        FROM TAMIA.Visita V WITH (NOLOCK)
        LEFT JOIN TAMIA.ResultadoVisita RV WITH (NOLOCK) ON RV.iIdResultadoVisita = V.iIdResultadoVisita
        WHERE V.iIdEmpresa = @iIdEmpresa AND V.bDeleted = 0 AND V.iIdCliente = @iIdCliente
        GROUP BY RV.vchDescripcion, RV.bEfectivo
        ORDER BY COUNT(1) DESC;

        /* 4) Filas GIRO_CATALOGO (sugeridos aprobados + existentes en BD) */
        ;WITH GirosDisp AS
        (
            SELECT vchGiro FROM (VALUES
                ('Restaurantes'),
                ('Gorditas / Taquerías'),
                ('Loncherías / Cenadurías'),
                ('Abarrotes / Misceláneas'),
                ('Escuelas / Cafeterías'),
                ('Hoteles'),
                ('Carnicerías / Comida'),
                ('Particular')
            ) S(vchGiro)
            UNION
            SELECT DISTINCT LTRIM(RTRIM(vchDescripcion))
            FROM TAMIA.CategoriaCliente WITH (NOLOCK)
            WHERE iIdEmpresa = @iIdEmpresa AND bEnabled = 1 AND LEN(LTRIM(RTRIM(vchDescripcion))) > 0
            UNION
            SELECT DISTINCT LTRIM(RTRIM(vchGiro))
            FROM TAMIA.ClienteSegmento WITH (NOLOCK)
            WHERE LEN(LTRIM(RTRIM(vchGiro))) > 0
        )
        INSERT INTO #Result (vchTipoRegistro, vchEtiqueta)
        SELECT 'GIRO_CATALOGO', vchGiro
        FROM GirosDisp
        WHERE vchGiro <> 'Sin giro'
        ORDER BY vchGiro ASC;

        DROP TABLE #MatrizDias;
        DROP TABLE #VendCli;
        DROP TABLE #EvCli;
    END TRY
    BEGIN CATCH
        INSERT INTO #Result (bResult, vchMessage)
        VALUES (0, CONCAT('spGetClienteExpediente: ', ERROR_MESSAGE(), ' (línea ', ERROR_LINE(), ')'));
    END CATCH;

    SELECT * FROM #Result;
    DROP TABLE #Result;
END
GO


/* ============================================================================
   3. TAMIA.spGetClienteEvolucionYMix
   Propósito: Bloque analítico "¿Compra más o menos?":
              - KPI_PERIODO: Comparativa exacta vs. periodo anterior equivalente
                             (o Histórico completo sin falsos ceros).
              - SERIE:       Evolución temporal agrupada por DIA | SEMANA | MES.
              - CAMBIO_PRODUCTO: Detección por sabor y presentación (Subió, Bajó,
                             Dejó de pedir, Nuevo sabor, Igual).
============================================================================ */
IF OBJECT_ID(N'TAMIA.spGetClienteEvolucionYMix') IS NULL
    EXEC(N'CREATE PROCEDURE TAMIA.spGetClienteEvolucionYMix AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAMIA.spGetClienteEvolucionYMix
(
    @iIdEmpresa     INT = 1,
    @iIdCliente     INT,
    @dtFechaInicio  DATE,
    @dtFechaFin     DATE,
    @vchAgrupacion  VARCHAR(20) = 'SEMANA', -- DIA | SEMANA | MES
    @bHistorico     BIT = 0
)
AS
BEGIN
    SET NOCOUNT ON;

    CREATE TABLE #Result
    (
        bResult                     BIT DEFAULT (1),
        vchMessage                  VARCHAR(500) DEFAULT (''),
        vchTipoRegistro             VARCHAR(25) DEFAULT (''), -- KPI_PERIODO | SERIE | CAMBIO_PRODUCTO
        -- Fechas y etiquetas
        dtFechaBucket               DATE DEFAULT ('1900-01-01'),
        dtPrevInicio                DATE DEFAULT ('1900-01-01'),
        dtPrevFin                   DATE DEFAULT ('1900-01-01'),
        vchEtiqueta                 VARCHAR(120) DEFAULT (''),
        vchSabor                    VARCHAR(100) DEFAULT (''),
        vchPresentacion             VARCHAR(60) DEFAULT (''),
        iIdProducto                 INT DEFAULT (0),
        -- Métricas actuales vs. previas
        mImporteActual              MONEY DEFAULT (0),
        mImportePrevio              MONEY DEFAULT (0),
        mDeltaImporte               MONEY DEFAULT (0),
        dcLitrosActual              DECIMAL(18,2) DEFAULT (0),
        dcLitrosPrevio              DECIMAL(18,2) DEFAULT (0),
        dcDeltaLitros               DECIMAL(18,2) DEFAULT (0),
        dcUnidadesActual            DECIMAL(18,2) DEFAULT (0),
        dcUnidadesPrevio            DECIMAL(18,2) DEFAULT (0),
        dcDeltaUnidades             DECIMAL(18,2) DEFAULT (0),
        iPedidosActual              INT DEFAULT (0),
        iPedidosPrevio              INT DEFAULT (0),
        mTicketPromedio             MONEY DEFAULT (0),
        dcLitrosPorPedido           DECIMAL(18,2) DEFAULT (0),
        dcUnidadesPorPedido         DECIMAL(18,2) DEFAULT (0),
        bTienePeriodoPrevio         BIT DEFAULT (0),
        dcVariacionPct              DECIMAL(9,2) DEFAULT (0),
        dcParticipacionPct          DECIMAL(9,2) DEFAULT (0),
        vchEstadoCambio             VARCHAR(30) DEFAULT (''),
        vchTendenciaEtiqueta        VARCHAR(80) DEFAULT (''),
        iCicloRecompraDias          INT DEFAULT (0),
        iDiasSinComprar             INT DEFAULT (-1)
    );

    BEGIN TRY
        IF @iIdEmpresa <= 0 SET @iIdEmpresa = 1;
        DECLARE @agrup VARCHAR(20) = UPPER(ISNULL(NULLIF(LTRIM(RTRIM(@vchAgrupacion)), ''), 'SEMANA'));

        DECLARE @dtRef DATE = ISNULL(
            (SELECT MAX(dtFechaNegocio) FROM TAMIA.Pedido WITH (NOLOCK) WHERE iIdEmpresa = @iIdEmpresa AND bDeleted = 0),
            CAST(GETDATE() AS DATE)
        );

        DECLARE @dtPrimCompra DATE = NULL, @dtUltCompra DATE = NULL, @iDiasCompraHist INT = 0, @iPedHist INT = 0;
        SELECT
            @dtPrimCompra = MIN(dtFechaNegocio),
            @dtUltCompra = MAX(dtFechaNegocio),
            @iDiasCompraHist = COUNT(DISTINCT dtFechaNegocio),
            @iPedHist = COUNT(1)
        FROM TAMIA.Pedido WITH (NOLOCK)
        WHERE iIdEmpresa = @iIdEmpresa AND bDeleted = 0
          AND vchEstatusOperativo <> 'CANCELLED'
          AND vchTipoVenta IN ('PRESALE', 'ROUTESALE')
          AND iIdCliente = @iIdCliente;

        IF @bHistorico = 1
        BEGIN
            SET @dtFechaInicio = ISNULL(@dtPrimCompra, DATEADD(MONTH, -6, @dtRef));
            SET @dtFechaFin = @dtRef;
        END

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

        /* Pedidos del periodo actual y previo */
        DECLARE @mAct MONEY = 0, @mPrev MONEY = 0, @iPedAct INT = 0, @iPedPrev INT = 0;
        SELECT
            @mAct = ISNULL(SUM(CASE WHEN dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin THEN mTotal ELSE 0 END), 0),
            @mPrev = CASE WHEN @bHistorico = 1 THEN 0 ELSE ISNULL(SUM(CASE WHEN dtFechaNegocio BETWEEN @dtPrevInicio AND @dtPrevFin THEN mTotal ELSE 0 END), 0) END,
            @iPedAct = ISNULL(SUM(CASE WHEN dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin THEN 1 ELSE 0 END), 0),
            @iPedPrev = CASE WHEN @bHistorico = 1 THEN 0 ELSE ISNULL(SUM(CASE WHEN dtFechaNegocio BETWEEN @dtPrevInicio AND @dtPrevFin THEN 1 ELSE 0 END), 0) END
        FROM TAMIA.Pedido WITH (NOLOCK)
        WHERE iIdEmpresa = @iIdEmpresa AND bDeleted = 0
          AND vchEstatusOperativo <> 'CANCELLED'
          AND vchTipoVenta IN ('PRESALE', 'ROUTESALE')
          AND iIdCliente = @iIdCliente
          AND dtFechaNegocio BETWEEN (CASE WHEN @bHistorico = 1 THEN @dtFechaInicio ELSE @dtPrevInicio END) AND @dtFechaFin;

        /* Partidas del periodo actual y previo */
        SELECT
            P.iIdPedido,
            P.dtFechaNegocio,
            PD.iIdProducto,
            ISNULL(NULLIF(LTRIM(RTRIM(PA.vchSabor)), ''), ISNULL(PR.vchDescripcion, 'Producto')) AS vchSabor,
            ISNULL(NULLIF(LTRIM(RTRIM(PA.vchPresentacion)), ''), '1 L') AS vchPresentacion,
            CASE WHEN PD.bDevolucion = 0 THEN PD.dcCantidad ELSE 0 END AS dcUnidades,
            CASE WHEN PD.bDevolucion = 0 THEN PD.dcCantidad * ISNULL(PA.dcLitrosPorUnidad, 1.0) ELSE 0 END AS dcLitros,
            CASE WHEN PD.bDevolucion = 0 THEN PD.mTotal ELSE 0 END AS mImporte,
            CASE WHEN P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin THEN 1 ELSE 0 END AS bEsActual
        INTO #PartidasVentana
        FROM TAMIA.Pedido P WITH (NOLOCK)
        INNER JOIN TAMIA.PedidoDetalle PD WITH (NOLOCK) ON PD.iIdPedido = P.iIdPedido
        LEFT JOIN TAMIA.Producto PR WITH (NOLOCK) ON PR.iIdProducto = PD.iIdProducto
        LEFT JOIN TAMIA.ProductoAtributo PA WITH (NOLOCK) ON PA.iIdProducto = PD.iIdProducto
        WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
          AND P.vchEstatusOperativo <> 'CANCELLED'
          AND P.vchTipoVenta IN ('PRESALE', 'ROUTESALE')
          AND P.iIdCliente = @iIdCliente
          AND P.dtFechaNegocio BETWEEN (CASE WHEN @bHistorico = 1 THEN @dtFechaInicio ELSE @dtPrevInicio END) AND @dtFechaFin;

        DECLARE
            @dcLitAct DECIMAL(18,2) = CAST(ROUND(ISNULL((SELECT SUM(dcLitros) FROM #PartidasVentana WHERE bEsActual = 1), 0), 2) AS DECIMAL(18,2)),
            @dcLitPrev DECIMAL(18,2) = CASE WHEN @bHistorico = 1 THEN 0 ELSE CAST(ROUND(ISNULL((SELECT SUM(dcLitros) FROM #PartidasVentana WHERE bEsActual = 0), 0), 2) AS DECIMAL(18,2)) END,
            @dcUdsAct DECIMAL(18,2) = CAST(ROUND(ISNULL((SELECT SUM(dcUnidades) FROM #PartidasVentana WHERE bEsActual = 1), 0), 2) AS DECIMAL(18,2)),
            @dcUdsPrev DECIMAL(18,2) = CASE WHEN @bHistorico = 1 THEN 0 ELSE CAST(ROUND(ISNULL((SELECT SUM(dcUnidades) FROM #PartidasVentana WHERE bEsActual = 0), 0), 2) AS DECIMAL(18,2)) END;

        DECLARE @iDiasSinComp INT = CASE WHEN @dtUltCompra IS NULL THEN -1 ELSE DATEDIFF(DAY, @dtUltCompra, @dtRef) END;
        DECLARE @iCiclo INT = CASE
            WHEN @iDiasCompraHist >= 2 AND DATEDIFF(DAY, @dtPrimCompra, @dtUltCompra) > 0
            THEN CAST(ROUND(CAST(DATEDIFF(DAY, @dtPrimCompra, @dtUltCompra) AS FLOAT) / (@iDiasCompraHist - 1), 0) AS INT)
            ELSE 0
        END;

        DECLARE @bTienePrev BIT = CASE
            WHEN @bHistorico = 1 THEN 0
            WHEN @mPrev > 0 AND (@dtPrimCompra IS NULL OR @dtPrimCompra < @dtFechaInicio) THEN 1
            ELSE 0
        END;

        DECLARE @dcVarPct DECIMAL(9,2) = CASE
            WHEN @bTienePrev = 1 THEN CAST(ROUND(((@mAct - @mPrev) / @mPrev) * 100.0, 1) AS DECIMAL(9,2))
            ELSE 0
        END;

        DECLARE @vchEstadoTend VARCHAR(30) =
            CASE
                WHEN @iPedHist = 0 THEN 'SIN_COMPRAS'
                WHEN @bHistorico = 1 THEN 'HISTORICO'
                WHEN @dtPrimCompra >= @dtFechaInicio THEN 'NUEVO'
                WHEN @mAct = 0 AND @iDiasSinComp >= (CASE WHEN @iCiclo > 10 THEN @iCiclo * 2 ELSE 21 END) THEN 'RIESGO'
                WHEN @mPrev = 0 AND @mAct > 0 THEN 'CRECIMIENTO'
                WHEN @bTienePrev = 1 AND @dcVarPct >= 10.0 THEN 'CRECIMIENTO'
                WHEN @bTienePrev = 1 AND @dcVarPct <= -10.0 THEN 'BAJANDO'
                ELSE 'ESTABLE'
            END;

        DECLARE @vchEtiqTend VARCHAR(80) =
            CASE @vchEstadoTend
                WHEN 'HISTORICO'   THEN 'Acumulado histórico completo'
                WHEN 'NUEVO'       THEN 'Sin periodo previo (Cliente nuevo)'
                WHEN 'SIN_COMPRAS' THEN 'Sin compras registradas'
                WHEN 'CRECIMIENTO' THEN CASE WHEN @mPrev = 0 AND @mAct > 0 THEN 'Reactivado en este periodo' ELSE 'En crecimiento vs. periodo previo' END
                WHEN 'BAJANDO'     THEN 'Disminuyendo consumo vs. periodo previo'
                WHEN 'RIESGO'      THEN 'Sin recompra reciente (En riesgo)'
                ELSE 'Consumo estable vs. periodo previo'
            END;

        /* 1) Fila KPI_PERIODO */
        INSERT INTO #Result
        (
            vchTipoRegistro,
            dtFechaBucket, dtPrevInicio, dtPrevFin,
            mImporteActual, mImportePrevio, mDeltaImporte,
            dcLitrosActual, dcLitrosPrevio, dcDeltaLitros,
            dcUnidadesActual, dcUnidadesPrevio, dcDeltaUnidades,
            iPedidosActual, iPedidosPrevio,
            mTicketPromedio, dcLitrosPorPedido, dcUnidadesPorPedido,
            bTienePeriodoPrevio, dcVariacionPct,
            vchEstadoCambio, vchTendenciaEtiqueta,
            iCicloRecompraDias, iDiasSinComprar
        )
        VALUES
        (
            'KPI_PERIODO',
            @dtFechaInicio, @dtPrevInicio, @dtPrevFin,
            @mAct, @mPrev, @mAct - @mPrev,
            @dcLitAct, @dcLitPrev, @dcLitAct - @dcLitPrev,
            @dcUdsAct, @dcUdsPrev, @dcUdsAct - @dcUdsPrev,
            @iPedAct, @iPedPrev,
            CASE WHEN @iPedAct = 0 THEN 0 ELSE @mAct / @iPedAct END,
            CASE WHEN @iPedAct = 0 THEN 0 ELSE CAST(ROUND(@dcLitAct / @iPedAct, 2) AS DECIMAL(18,2)) END,
            CASE WHEN @iPedAct = 0 THEN 0 ELSE CAST(ROUND(@dcUdsAct / @iPedAct, 2) AS DECIMAL(18,2)) END,
            @bTienePrev, @dcVarPct,
            @vchEstadoTend, @vchEtiqTend,
            @iCiclo, @iDiasSinComp
        );

        /* 2) Filas SERIE (agrupadas por DIA | SEMANA | MES sobre el periodo actual) */
        ;WITH PedidosSerie AS
        (
            SELECT
                P.iIdPedido,
                P.dtFechaNegocio,
                P.mTotal,
                CASE
                    WHEN @agrup = 'MES'    THEN DATEFROMPARTS(YEAR(P.dtFechaNegocio), MONTH(P.dtFechaNegocio), 1)
                    WHEN @agrup = 'SEMANA' THEN DATEADD(DAY, -(((DATEDIFF(DAY, '19000101', P.dtFechaNegocio) % 7) + 7) % 7), P.dtFechaNegocio)
                    ELSE P.dtFechaNegocio
                END AS dtBucket
            FROM TAMIA.Pedido P WITH (NOLOCK)
            WHERE P.iIdEmpresa = @iIdEmpresa AND P.bDeleted = 0
              AND P.vchEstatusOperativo <> 'CANCELLED'
              AND P.vchTipoVenta IN ('PRESALE', 'ROUTESALE')
              AND P.iIdCliente = @iIdCliente
              AND P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin
        ),
        VolPorPedido AS
        (
            SELECT
                iIdPedido,
                SUM(dcUnidades) AS dcUds,
                SUM(dcLitros) AS dcLit
            FROM #PartidasVentana
            WHERE bEsActual = 1
            GROUP BY iIdPedido
        )
        INSERT INTO #Result
        (
            vchTipoRegistro, dtFechaBucket, vchEtiqueta,
            mImporteActual, dcLitrosActual, dcUnidadesActual, iPedidosActual, mTicketPromedio
        )
        SELECT
            'SERIE',
            PS.dtBucket,
            CASE
                WHEN @agrup = 'MES' THEN
                    CONCAT(
                        CASE MONTH(PS.dtBucket)
                            WHEN 1 THEN 'Ene' WHEN 2 THEN 'Feb' WHEN 3 THEN 'Mar' WHEN 4 THEN 'Abr'
                            WHEN 5 THEN 'May' WHEN 6 THEN 'Jun' WHEN 7 THEN 'Jul' WHEN 8 THEN 'Ago'
                            WHEN 9 THEN 'Sep' WHEN 10 THEN 'Oct' WHEN 11 THEN 'Nov' ELSE 'Dic'
                        END,
                        ' ', YEAR(PS.dtBucket)
                    )
                WHEN @agrup = 'SEMANA' THEN CONCAT('Sem ', FORMAT(PS.dtBucket, 'dd/MM'))
                ELSE FORMAT(PS.dtBucket, 'dd/MM')
            END,
            SUM(PS.mTotal),
            CAST(ROUND(ISNULL(SUM(VP.dcLit), 0), 2) AS DECIMAL(18,2)),
            CAST(ROUND(ISNULL(SUM(VP.dcUds), 0), 2) AS DECIMAL(18,2)),
            COUNT(1),
            AVG(PS.mTotal)
        FROM PedidosSerie PS
        LEFT JOIN VolPorPedido VP ON VP.iIdPedido = PS.iIdPedido
        GROUP BY PS.dtBucket
        ORDER BY PS.dtBucket ASC;

        /* 3) Filas CAMBIO_PRODUCTO: comparativa por Sabor + Presentación */
        ;WITH MixComp AS
        (
            SELECT
                MIN(iIdProducto) AS iIdProducto,
                vchSabor,
                vchPresentacion,
                CAST(ROUND(SUM(CASE WHEN bEsActual = 1 THEN dcUnidades ELSE 0 END), 2) AS DECIMAL(18,2)) AS dcUdsAct,
                CAST(ROUND(SUM(CASE WHEN bEsActual = 0 THEN dcUnidades ELSE 0 END), 2) AS DECIMAL(18,2)) AS dcUdsPrev,
                CAST(ROUND(SUM(CASE WHEN bEsActual = 1 THEN dcLitros ELSE 0 END), 2) AS DECIMAL(18,2)) AS dcLitAct,
                CAST(ROUND(SUM(CASE WHEN bEsActual = 0 THEN dcLitros ELSE 0 END), 2) AS DECIMAL(18,2)) AS dcLitPrev,
                SUM(CASE WHEN bEsActual = 1 THEN mImporte ELSE 0 END) AS mImpAct,
                SUM(CASE WHEN bEsActual = 0 THEN mImporte ELSE 0 END) AS mImpPrev
            FROM #PartidasVentana
            GROUP BY vchSabor, vchPresentacion
        )
        INSERT INTO #Result
        (
            vchTipoRegistro,
            iIdProducto, vchSabor, vchPresentacion,
            dcUnidadesActual, dcUnidadesPrevio, dcDeltaUnidades,
            dcLitrosActual, dcLitrosPrevio, dcDeltaLitros,
            mImporteActual, mImportePrevio, mDeltaImporte,
            bTienePeriodoPrevio, dcVariacionPct, dcParticipacionPct,
            vchEstadoCambio
        )
        SELECT
            'CAMBIO_PRODUCTO',
            MC.iIdProducto, MC.vchSabor, MC.vchPresentacion,
            MC.dcUdsAct,
            CASE WHEN @bHistorico = 1 THEN 0 ELSE MC.dcUdsPrev END,
            CASE WHEN @bHistorico = 1 THEN 0 ELSE MC.dcUdsAct - MC.dcUdsPrev END,
            MC.dcLitAct,
            CASE WHEN @bHistorico = 1 THEN 0 ELSE MC.dcLitPrev END,
            CASE WHEN @bHistorico = 1 THEN 0 ELSE MC.dcLitAct - MC.dcLitPrev END,
            MC.mImpAct,
            CASE WHEN @bHistorico = 1 THEN 0 ELSE MC.mImpPrev END,
            CASE WHEN @bHistorico = 1 THEN 0 ELSE MC.mImpAct - MC.mImpPrev END,
            CAST(CASE WHEN @bHistorico = 0 AND MC.dcUdsPrev > 0 THEN 1 ELSE 0 END AS BIT),
            CASE
                WHEN @bHistorico = 0 AND MC.dcUdsPrev > 0
                THEN CAST(ROUND(((MC.dcUdsAct - MC.dcUdsPrev) / MC.dcUdsPrev) * 100.0, 1) AS DECIMAL(9,2))
                ELSE 0
            END,
            CASE
                WHEN @mAct <= 0 THEN 0
                ELSE CAST(ROUND((MC.mImpAct / @mAct) * 100.0, 1) AS DECIMAL(9,2))
            END,
            CASE
                WHEN @bHistorico = 1 THEN 'ACTIVO'
                WHEN MC.dcUdsPrev > 0 AND MC.dcUdsAct = 0 THEN 'DEJO_DE_PEDIR'
                WHEN MC.dcUdsPrev = 0 AND MC.dcUdsAct > 0 THEN CASE WHEN @bTienePrev = 1 THEN 'NUEVO_SABOR' ELSE 'ACTIVO' END
                WHEN MC.dcUdsAct > MC.dcUdsPrev THEN 'SUBIO'
                WHEN MC.dcUdsAct < MC.dcUdsPrev THEN 'BAJO'
                ELSE 'IGUAL'
            END
        FROM MixComp MC
        WHERE MC.dcUdsAct > 0 OR (@bHistorico = 0 AND MC.dcUdsPrev > 0)
        ORDER BY
            CASE WHEN MC.dcUdsPrev > 0 AND MC.dcUdsAct = 0 THEN 0 ELSE 1 END ASC,
            MC.mImpAct DESC,
            MC.mImpPrev DESC;

        DROP TABLE #PartidasVentana;
    END TRY
    BEGIN CATCH
        INSERT INTO #Result (bResult, vchMessage)
        VALUES (0, CONCAT('spGetClienteEvolucionYMix: ', ERROR_MESSAGE(), ' (línea ', ERROR_LINE(), ')'));
    END CATCH;

    SELECT * FROM #Result;
    DROP TABLE #Result;
END
GO


/* ============================================================================
   4. TAMIA.spGetClienteHistorial
   Propósito: Ranking completo de preferencia de sabores/presentaciones del
              cliente + historial cronológico de pedidos (con resumen de
              mercancía inline) + bitácora de visitas sin venta.
============================================================================ */
IF OBJECT_ID(N'TAMIA.spGetClienteHistorial') IS NULL
    EXEC(N'CREATE PROCEDURE TAMIA.spGetClienteHistorial AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAMIA.spGetClienteHistorial
(
    @iIdEmpresa     INT = 1,
    @iIdCliente     INT,
    @dtFechaInicio  DATE = NULL,
    @dtFechaFin     DATE = NULL,
    @iTopPedidos    INT = 150
)
AS
BEGIN
    SET NOCOUNT ON;

    CREATE TABLE #Result
    (
        bResult                 BIT DEFAULT (1),
        vchMessage              VARCHAR(500) DEFAULT (''),
        vchTipoRegistro         VARCHAR(25) DEFAULT (''), -- RANKING_SABOR | PEDIDO | VISITA_SIN_VENTA
        iIdPedido               INT DEFAULT (0),
        biIdHandy               BIGINT DEFAULT (0),
        iIdProducto             INT DEFAULT (0),
        iIdUsuario              INT DEFAULT (0),
        dtFecha                 DATE DEFAULT ('1900-01-01'),
        vchHora                 VARCHAR(15) DEFAULT (''),
        vchSabor                VARCHAR(100) DEFAULT (''),
        vchPresentacion         VARCHAR(60) DEFAULT (''),
        vchVendedor             VARCHAR(150) DEFAULT (''),
        vchMotivo               VARCHAR(150) DEFAULT (''),
        vchResumenProductos     VARCHAR(500) DEFAULT (''),
        dcUnidades              DECIMAL(18,2) DEFAULT (0),
        dcLitros                DECIMAL(18,2) DEFAULT (0),
        mImporte                MONEY DEFAULT (0),
        dcParticipacionPct      DECIMAL(9,2) DEFAULT (0),
        iConteo                 INT DEFAULT (0)
    );

    BEGIN TRY
        IF @iIdEmpresa <= 0 SET @iIdEmpresa = 1;
        IF ISNULL(@iTopPedidos, 0) <= 0 SET @iTopPedidos = 150;
        IF @iTopPedidos > 500 SET @iTopPedidos = 500;

        DECLARE @bTodo BIT = CASE WHEN @dtFechaInicio IS NULL OR @dtFechaInicio <= '1900-01-02' THEN 1 ELSE 0 END;

        /* 1) Ranking individualizado de Sabores y Presentaciones del cliente */
        ;WITH PartidasCli AS
        (
            SELECT
                P.iIdPedido,
                P.dtFechaNegocio,
                PD.iIdProducto,
                ISNULL(NULLIF(LTRIM(RTRIM(PA.vchSabor)), ''), ISNULL(PR.vchDescripcion, 'Producto')) AS vchSabor,
                ISNULL(NULLIF(LTRIM(RTRIM(PA.vchPresentacion)), ''), '1 L') AS vchPresentacion,
                PD.dcCantidad AS dcUnidades,
                PD.dcCantidad * ISNULL(PA.dcLitrosPorUnidad, 1.0) AS dcLitros,
                PD.mTotal AS mImporte
            FROM TAMIA.Pedido P WITH (NOLOCK)
            INNER JOIN TAMIA.PedidoDetalle PD WITH (NOLOCK) ON PD.iIdPedido = P.iIdPedido
            LEFT JOIN TAMIA.Producto PR WITH (NOLOCK) ON PR.iIdProducto = PD.iIdProducto
            LEFT JOIN TAMIA.ProductoAtributo PA WITH (NOLOCK) ON PA.iIdProducto = PD.iIdProducto
            WHERE P.iIdEmpresa = @iIdEmpresa
              AND P.bDeleted = 0
              AND P.vchEstatusOperativo <> 'CANCELLED'
              AND P.vchTipoVenta IN ('PRESALE', 'ROUTESALE')
              AND P.iIdCliente = @iIdCliente
              AND PD.bDevolucion = 0
              AND (@bTodo = 1 OR P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin)
        )
        SELECT * INTO #PartCli FROM PartidasCli;

        DECLARE @mTotMix MONEY = ISNULL((SELECT SUM(mImporte) FROM #PartCli), 0);

        INSERT INTO #Result
        (
            vchTipoRegistro, iIdProducto, vchSabor, vchPresentacion,
            dcUnidades, dcLitros, mImporte, dcParticipacionPct, iConteo, dtFecha
        )
        SELECT
            'RANKING_SABOR',
            MIN(iIdProducto),
            vchSabor,
            vchPresentacion,
            CAST(ROUND(SUM(dcUnidades), 2) AS DECIMAL(18,2)),
            CAST(ROUND(SUM(dcLitros), 2) AS DECIMAL(18,2)),
            SUM(mImporte),
            CASE WHEN @mTotMix <= 0 THEN 0 ELSE CAST(ROUND((SUM(mImporte) / @mTotMix) * 100.0, 1) AS DECIMAL(9,2)) END,
            COUNT(DISTINCT iIdPedido),
            MAX(dtFechaNegocio)
        FROM #PartCli
        GROUP BY vchSabor, vchPresentacion
        ORDER BY SUM(mImporte) DESC, SUM(dcUnidades) DESC;

        /* 2) Resumen de mercancía por pedido para vista rápida en tabla */
        ;WITH LineasAgrup AS
        (
            SELECT
                iIdPedido,
                CONCAT(vchSabor, ' ', vchPresentacion, ' (', CAST(CAST(ROUND(SUM(dcUnidades), 0) AS INT) AS VARCHAR(12)), ')') AS vchItem,
                SUM(dcUnidades) AS dcUds,
                SUM(dcLitros) AS dcLit,
                SUM(mImporte) AS mImp
            FROM #PartCli
            GROUP BY iIdPedido, vchSabor, vchPresentacion
        )
        SELECT
            iIdPedido,
            CAST(ROUND(SUM(dcUds), 2) AS DECIMAL(18,2)) AS dcUnidades,
            CAST(ROUND(SUM(dcLit), 2) AS DECIMAL(18,2)) AS dcLitros,
            COUNT(1) AS iSaboresDistintos,
            LEFT(STRING_AGG(vchItem, ' · ') WITHIN GROUP (ORDER BY mImp DESC), 490) AS vchResumen
        INTO #ResumenPedido
        FROM LineasAgrup
        GROUP BY iIdPedido;

        INSERT INTO #Result
        (
            vchTipoRegistro, iIdPedido, biIdHandy, dtFecha, vchHora,
            iIdUsuario, vchVendedor, vchMotivo, vchResumenProductos,
            dcUnidades, dcLitros, mImporte, iConteo
        )
        SELECT TOP (@iTopPedidos)
            'PEDIDO',
            P.iIdPedido,
            P.biIdHandy,
            P.dtFechaNegocio,
            CASE
                WHEN P.dtCapturaUtc > '1900-01-02'
                THEN FORMAT(
                    CAST(P.dtCapturaUtc AT TIME ZONE 'UTC' AT TIME ZONE 'Central Standard Time (Mexico)' AS DATETIME2(0)),
                    'HH:mm'
                )
                ELSE ''
            END,
            ISNULL(P.iIdUsuario, 0),
            ISNULL(NULLIF(LTRIM(RTRIM(U.vchNombre)), ''), 'Sin repartidor'),
            CASE WHEN P.vchTipoVenta = 'PRESALE' THEN 'Preventa' ELSE 'Venta en ruta' END,
            ISNULL(RP.vchResumen, ''),
            ISNULL(RP.dcUnidades, 0),
            ISNULL(RP.dcLitros, 0),
            P.mTotal,
            ISNULL(RP.iSaboresDistintos, 0)
        FROM TAMIA.Pedido P WITH (NOLOCK)
        LEFT JOIN TAMIA.Usuario U WITH (NOLOCK) ON U.iIdUsuario = P.iIdUsuario
        LEFT JOIN #ResumenPedido RP ON RP.iIdPedido = P.iIdPedido
        WHERE P.iIdEmpresa = @iIdEmpresa
          AND P.bDeleted = 0
          AND P.vchEstatusOperativo <> 'CANCELLED'
          AND P.vchTipoVenta IN ('PRESALE', 'ROUTESALE')
          AND P.iIdCliente = @iIdCliente
          AND (@bTodo = 1 OR P.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin)
        ORDER BY P.dtFechaNegocio DESC, P.iIdPedido DESC;

        /* 3) Visitas sin venta registradas en el rango */
        INSERT INTO #Result
        (
            vchTipoRegistro, dtFecha, vchHora, iIdUsuario, vchVendedor, vchMotivo, iConteo
        )
        SELECT TOP (50)
            'VISITA_SIN_VENTA',
            V.dtFechaNegocio,
            CASE
                WHEN V.dtInicioUtc > '1900-01-02'
                THEN FORMAT(
                    CAST(V.dtInicioUtc AT TIME ZONE 'UTC' AT TIME ZONE 'Central Standard Time (Mexico)' AS DATETIME2(0)),
                    'HH:mm'
                )
                ELSE ''
            END,
            ISNULL(V.iIdUsuario, 0),
            ISNULL(NULLIF(LTRIM(RTRIM(U.vchNombre)), ''), 'Sin repartidor'),
            ISNULL(NULLIF(LTRIM(RTRIM(RV.vchDescripcion)), ''), 'Visita sin pedido'),
            ISNULL(V.iMinutosDuracion, 0)
        FROM TAMIA.Visita V WITH (NOLOCK)
        LEFT JOIN TAMIA.ResultadoVisita RV WITH (NOLOCK) ON RV.iIdResultadoVisita = V.iIdResultadoVisita
        LEFT JOIN TAMIA.Usuario U WITH (NOLOCK) ON U.iIdUsuario = V.iIdUsuario
        WHERE V.iIdEmpresa = @iIdEmpresa
          AND V.bDeleted = 0
          AND V.iIdCliente = @iIdCliente
          AND ISNULL(RV.bEfectivo, 0) = 0
          AND (@bTodo = 1 OR V.dtFechaNegocio BETWEEN @dtFechaInicio AND @dtFechaFin)
        ORDER BY V.dtFechaNegocio DESC, V.dtInicioUtc DESC;

        DROP TABLE #ResumenPedido;
        DROP TABLE #PartCli;
    END TRY
    BEGIN CATCH
        INSERT INTO #Result (bResult, vchMessage)
        VALUES (0, CONCAT('spGetClienteHistorial: ', ERROR_MESSAGE(), ' (línea ', ERROR_LINE(), ')'));
    END CATCH;

    SELECT * FROM #Result;
    DROP TABLE #Result;
END
GO


/* ============================================================================
   5. TAMIA.spSaveClienteGiro
   Propósito: Guardar o limpiar el Giro Comercial del cliente en TAMIA.ClienteSegmento
              para que la sincronización automática de Handy jamás sobrescriba
              las clasificaciones manuales del backoffice.
============================================================================ */
IF OBJECT_ID(N'TAMIA.spSaveClienteGiro') IS NULL
    EXEC(N'CREATE PROCEDURE TAMIA.spSaveClienteGiro AS SET NOCOUNT ON;');
GO

ALTER PROCEDURE TAMIA.spSaveClienteGiro
(
    @iIdEmpresa INT = 1,
    @iIdCliente INT,
    @vchGiro    VARCHAR(80) = '',
    @vchCanal   VARCHAR(40) = 'HORECA'
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @trancount INT = -1, @vchError VARCHAR(500) = '';
    DECLARE @vchGiroEfectivo VARCHAR(100) = 'Sin giro';
    DECLARE @bManual BIT = 0;

    DECLARE @Result TABLE
    (
        bResult             BIT DEFAULT (1),
        vchMessage          VARCHAR(500) DEFAULT (''),
        iIdCliente          INT DEFAULT (0),
        vchGiro             VARCHAR(100) DEFAULT (''),
        bTieneGiroManual    BIT DEFAULT (0)
    );

    BEGIN TRY
        IF @iIdEmpresa <= 0 SET @iIdEmpresa = 1;
        IF ISNULL(@iIdCliente, 0) <= 0
            THROW 50001, 'El identificador del cliente es inválido.', 1;

        IF NOT EXISTS (SELECT 1 FROM TAMIA.Cliente WITH (NOLOCK) WHERE iIdCliente = @iIdCliente AND iIdEmpresa = @iIdEmpresa AND bDeleted = 0)
            THROW 50002, 'El cliente no existe en el catálogo activo.', 1;

        SET @vchGiro = LTRIM(RTRIM(ISNULL(@vchGiro, '')));
        SET @vchCanal = ISNULL(NULLIF(LTRIM(RTRIM(@vchCanal)), ''), 'HORECA');

        IF UPPER(@vchGiro) = 'SIN GIRO' SET @vchGiro = '';

        SET @trancount = @@TRANCOUNT;
        IF @trancount > 0 SAVE TRANSACTION spSaveClienteGiro; ELSE BEGIN TRANSACTION;

        IF LEN(@vchGiro) = 0
        BEGIN
            -- Si el usuario limpia el giro manual, se elimina de ClienteSegmento y vuelve al de Handy o 'Sin giro'
            DELETE FROM TAMIA.ClienteSegmento WHERE iIdCliente = @iIdCliente;
        END
        ELSE IF EXISTS (SELECT 1 FROM TAMIA.ClienteSegmento WITH (UPDLOCK, HOLDLOCK) WHERE iIdCliente = @iIdCliente)
        BEGIN
            UPDATE TAMIA.ClienteSegmento
            SET vchGiro = @vchGiro,
                vchCanal = @vchCanal
            WHERE iIdCliente = @iIdCliente;
        END
        ELSE
        BEGIN
            INSERT INTO TAMIA.ClienteSegmento (iIdCliente, vchCanal, vchGiro)
            VALUES (@iIdCliente, @vchCanal, @vchGiro);
        END

        IF @trancount = 0 COMMIT TRANSACTION;

        SELECT
            @vchGiroEfectivo = COALESCE(NULLIF(LTRIM(RTRIM(CS.vchGiro)), ''), NULLIF(LTRIM(RTRIM(CC.vchDescripcion)), ''), 'Sin giro'),
            @bManual = CAST(CASE WHEN LEN(LTRIM(RTRIM(ISNULL(CS.vchGiro, '')))) > 0 THEN 1 ELSE 0 END AS BIT)
        FROM TAMIA.Cliente C WITH (NOLOCK)
        LEFT JOIN TAMIA.ClienteSegmento CS WITH (NOLOCK) ON CS.iIdCliente = C.iIdCliente
        LEFT JOIN TAMIA.CategoriaCliente CC WITH (NOLOCK) ON CC.iIdCategoriaCliente = C.iIdCategoriaCliente
        WHERE C.iIdCliente = @iIdCliente;
    END TRY
    BEGIN CATCH
        SET @vchError = CONVERT(VARCHAR(500), CONCAT('spSaveClienteGiro: ', ERROR_MESSAGE(), ' (línea ', ERROR_LINE(), ')'));
        IF @trancount = 0 AND XACT_STATE() <> 0 ROLLBACK TRANSACTION;
        ELSE IF @trancount > 0 AND XACT_STATE() = 1 ROLLBACK TRANSACTION spSaveClienteGiro;
    END CATCH;

    IF LEN(@vchError) > 0
        INSERT INTO @Result (bResult, vchMessage, iIdCliente) VALUES (0, @vchError, @iIdCliente);
    ELSE
        INSERT INTO @Result (bResult, vchMessage, iIdCliente, vchGiro, bTieneGiroManual)
        VALUES (1, 'Giro comercial actualizado correctamente.', @iIdCliente, @vchGiroEfectivo, @bManual);

    SELECT * FROM @Result;
END
GO

