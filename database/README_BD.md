# Base de datos AguasMirador (`TAMIA`)

Scripts iniciales Engrama para el **Dashboard Administrativo con IA** (Fase 1) y el espejo de lectura Handy (Fase 0).

## Cómo ejecutar

En SSMS o `sqlcmd`, sobre la base destino (misma cadena `EngramaCloudConnection` / catálogo acordado):

```sql
-- 1) Tablas / esquema
:r database/01_schema_y_sps_iniciales.sql

-- 2) Índices, TVP y SPs dashboard/IA
:r database/02_indices_tvp_y_sps.sql

-- 3) Upserts sync Handy + Cfg API key (obligatorio para el botón Sincronizar)
:r database/03_handy_sync_upserts.sql
```

Sin `sqlcmd`: abrir y ejecutar **en orden** `01` → `02` → `03`.

Si los objetos quedaron en el typo `TAIMA` (o en `AMIA`), ejecuta `14_migrate_TAIMA_to_TAMIA.sql` (conserva datos) y luego re-aplica `02` → `13` para que el cuerpo de los SPs use `TAMIA.*`. El script `05` está deprecado.

Si la data sigue en `TAIMA` y `TAMIA` está vacío: `15_copy_TAIMA_data_to_TAMIA.sql` (copia filas con IDENTITY; no toca tablas solo-TAMIA del espejo ampliado).

Higiene de nombres: `16_rename_constraints_TAMIA.sql` renombra `PK/FK/UQ/DF/CK_*AMIA_*` y `_*TAIMA_*` → `_*TAMIA_*` (sin tocar datos).

Tras corregir el cliente Handy (`format=json`), ejecuta `06_handy_reset_cursors_y_atributo.sql` (limpia cursores falsos, normaliza token, crea `spSaveProductoAtributo`) y dispara **Sincronización inicial** con ≥400 días.

Si los KPI de venta salen en 0 con pedidos ya migrados, ejecuta `07_fix_tipoventa_dashboard.sql` (mapea `Venta en ruta`/`Preventa` → `ROUTESALE`/`PRESALE`).

Tras sync Handy completo: aplica `13_dashboard_unidades_y_kpis.sql` (litros → unidades; KPIs sin Cobranza/FillRate/Merma tipada en 0).
Drill-downs + `iIdEntidad` clientes + PROM_UNIDADES: aplica `17_dashboard_detalles_y_kpis.sql`.
Módulo **Distribuidores y Rutas** + corrección de litros fraccionarios (`1/2L` → `500 ml` = `0.50 L`): aplica `21_distribuidores_y_rutas.sql`.

Copia Engrama del repo: [`AguasMirador/BaseDatos/`](../AguasMirador/BaseDatos/) apunta a estos mismos scripts (`ScritpCompleto.sql` es el índice de ejecución).

**Catálogo:** base `Engrama` (`EngramaCloudConnection`). **Esquema de pruebas:** `TAMIA` (todo el espejo Handy / dashboard / IA).

## Decisiones de modelado

| Decisión | Motivo |
|----------|--------|
| Esquema único **`TAMIA`** | Alineado al handoff del proyecto; aísla del `dbo` de plantillas Engrama (`Test_Table`). |
| Prefijos húngaros Engrama | `iId`, `vch`, `dt`, `b`, `m`, `dc`, `bi` (bigint Handy), `nvch` (JSON). |
| `biIdHandy` + `iId*` local | Upsert idempotente desde API Handy sin colisionar con IDENTITY local. |
| Columnas `NOT NULL` + defaults | Estándar MetodologiaEngrama `1- Base de Datos.md` (vacío / `1900-01-01` / `0`). |
| `dtFechaNegocio` (DATE) + `dt*Utc` | Sync con `dateCreated` UTC; análisis con fecha de campo local. |
| Merma vs devolución | `MotivoDevolucion.vchTipo` = `ullage` \| `return` (Handy `returnReason`). |
| `ProductoAtributo.dcLitrosPorUnidad` | Handy no trae litros; sin esto no hay KPI de volumen ni Tab 2 por sabor. |
| Capa `Res*` | Dashboard no suma hechos en cada clic; recalcular últimos N días post-sync. |
| `AnalisisIACache` + hash | Ahorro de tokens; vigencia `dtExpiracionUtc` / `bVigente`. |
| Resultsets tipados (`vchTipoRegistro`) | Un solo SP Engrama (`#Result` + `bResult`/`vchMessage`) alimenta varios bloques del tab. |
| FK selectivas | FKs fuertes solo en detalle local (PedidoDetalle, ProductoAtributo, IaHallazgo); el espejo Handy usa integridad por código/`biIdHandy` para no romper sync parcial. |

## Procedimientos iniciales

| SP | Uso |
|----|-----|
| `TAMIA.spGetDashboardEstadoGeneral` | Tab 1: KPI / SERIE / RUTA / ALERTA |
| `TAMIA.spGetMetricasMercadoYMerma` | Tab 2: SABOR / GIRO |
| `TAMIA.spGetDesempenoVendedoresRutas` | Tab 3: VENDEDOR / MOTIVO |
| `TAMIA.spGetResumenOperativoMedioDia` | Copiloto MCP (venta, check-in, ruta abierta) |
| `TAMIA.spSaveAnalisisIACache` | Guarda análisis + `DTIaHallazgo` |
| `TAMIA.spGetAnalisisIACache` | Lee caché vigente no expirada |
| `TAMIA.spSaveHandySyncCursor` | Checkpoint del Worker |

Parámetros de filtro estándar dashboard: `@iIdEmpresa`, `@dtFechaInicio`, `@dtFechaFin`, `@iIdRuta`, `@iIdVendedor` (`0` = todos).

## Supuestos

1. **Una empresa inicial** `iIdEmpresa = 1` (El Mirador). Multi-tenant preparado, no activado en UI.
2. **Handy es solo lectura** en esta fase; no hay write-back.
3. Campos exactos del JSON Handy se confirman con muestras reales; columnas “extra” se pueden ampliar sin romper prefijos.
4. Si un ítem de devolución llega **sin** `returnReason`, `RETURNSALE` cuenta como devolución; merma exige `ullage`.
5. Geocerca (`bDentroGeocerca`, `dcDistanciaClienteM`) se calcula en el Worker o en un `spSaveRecalcularResumenes` futuro (aún no incluido).
6. Zona horaria de negocio: `America/Mexico_City` en `CfgParametro`; el SP de mediodía usa conversión SQL Server (ajustar nombre de time zone según instancia).
7. Inventario a bordo del Copiloto queda **stub** (no hay sync de `/inventory` en Fase 1); el SP de mediodía reporta venta/visitas/ruta.

## Qué sigue (Fase 2+)

Tablas / SPs recomendados cuando se atacan liquidación y app móvil:

- `LiquidacionRuta`, `LiquidacionRutaDetalle`, `spSaveLiquidacionRuta`, `spGetLiquidacionRuta`
- `InventarioRuta` / movimientos de carga y descarga
- `ListaPrecio`, `PrecioCliente`, `Promocion` (cuando se gestione precios en AguasMirador)
- `spSavePedido` + `DTPedidoDetalle`, `spSaveRuta`, `spSaveCobranza`, `spSaveVisita` (upsert Worker)
- `spSaveRecalcularResumenes`, `spSaveGenerarAlertas`
- Tablas offline PWA: cola de sync saliente, evidencias de entrega (fotos), tickets térmicos
- Auditoría de anomalías de precio/GPS más fina + `spGetAuditoriaDatos`

## API Engrama (capa .NET)

Controlador: `api/DashboardInteligencia/…` (schema SQL `TAMIA` vía `shema: "TAMIA"` en `IDapperManagerHelper`).

| Endpoint | SP | Body |
|----------|----|------|
| `PostGetEstadoGeneral` | `spGetDashboardEstadoGeneral` | `DtoGetDashboardFiltro` |
| `PostGetMetricasMercado` | `spGetMetricasMercadoYMerma` | `DtoGetDashboardFiltro` |
| `PostGetDesempeno` | `spGetDesempenoVendedoresRutas` | `DtoGetDashboardFiltro` |
| `PostGetResumenOperativo` | `spGetResumenOperativoMedioDia` | `DtoGetResumenOperativo` |
| `PostGetAnalisisIACache` | `spGetAnalisisIACache` | `DtoGetAnalisisIACache` |
| `PostSaveAnalisisIACache` | `spSaveAnalisisIACache` + TVP `Hallazgos` | `DtoSaveAnalisisIACache` |
| `PostSaveHandySyncCursor` | `spSaveHandySyncCursor` | `DtoSaveHandySyncCursor` |

## Relación con el mock UI

Los `vchTipoRegistro` / campos de los `spGet*` mapean a filas Share (`DashboardEstadoGeneralRow`, etc.); el PWA ya consume `MainDashboardInteligencia` → estos `Post…` en los tabs 1-3 (vía `DashboardApiService`) y `MainHandySync` → `api/HandySync/*` en el panel de sincronización; los tabs 4-5 siguen con mock. Aplicar también `03_handy_sync_upserts.sql` (upserts del espejo Handy) antes de sincronizar.
