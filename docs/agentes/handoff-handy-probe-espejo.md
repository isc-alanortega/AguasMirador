# Handoff — Probe Handy → espejo ampliado → limpia

- **Fecha:** 2026-12-10 (America/Mexico_City)
- **Módulo:** Handy sync / Inteligencia Comercial (espejo TAMIA)
- **Estado:** `ui-lista` (botón probe) + backend probe/schema/sync

## Qué se entregó

1. **Probe exhaustivo** de 59 GET Handy v2 (`HandyEndpointCatalog`, `PostProbeAll`, bitácora `HandyProbeRun`/`HandyProbeResult`).
2. **Matriz tenant:** `docs/agentes/handy-probe-matriz.md` (run 1: 29 recursos con datos).
3. **Schema ampliado** (`database/11_ampliar_handy_espejo.sql`): Producto/Cliente + ListaPrecio, MetaVenta SP, InventarioHandy, Impuesto/SAT, etc.
4. **Sync ampliado** en `HandySyncOrchestrator` (priceList, salesGoal, inventory, tax, sat, creditNote, promotion, scheduledVisit, distance, deliveries…).
5. **UI:** botón «Probar todos los endpoints Handy» en `HandySyncPanel`.
6. **Limpia:** `database/12_limpia_espejo_sin_uso.sql` (auditoría; DROP comentados).

## Rutas API

- `POST api/HandySync/PostProbeAll`
- `POST api/HandySync/PostGetProbeLast`
- `POST api/HandySync/PostSyncNow` (full backfill reanuda cursor salesOrder)

## Conteos post-resync (2026-12-10)

| Tabla | Filas |
|-------|------:|
| Producto con precio | 19/19 |
| Cliente con teléfono | 404 |
| MetaVenta | 4 |
| InventarioHandy | 19 |
| ListaPrecio | 1 |
| ImpuestoHandy | 9 |
| SatCatalogoHandy (muestra 1 pág) | 203 |
| Pedidos espejo | ~11433 |

## Limpia aplicada (`12_limpia_espejo_sin_uso.sql`)

Drop: PromocionHandy, NotaCreditoHandy, MovimientoInventarioHandy, PedidoConciliacion, VisitaProgramadaHandy, PrecioClienteProducto (+ SPs). Sync ya no los llama.

## Pendientes coordinador

- Manual usuario: explicar probe vs sync.
- E2E: probe + sync + KPIs MetaVenta.
- Opcional: `UsuarioDistanciaDiaria` / `EntregaHandy` siguen 0 (endpoints anidados); re-probe tras harvest fix.
