# Handoff UI — AguasMirador

- **Esquema SQL Oficial:** `TAMIA` (pruebas; catálogo Engrama). Typo previo `TAIMA` → migrar con `database/14_migrate_TAIMA_to_TAMIA.sql` + reaplicar `02`→`13`.
- **Arquitectura:** `PlantillaPWA` (`.Share` + `.API` + `.PWA` Admin)
- **Puertos Locales:** API `5320` | Admin PWA `5321`
- **Regla Frontend:** Todo cambio de pantalla cliente/móvil se realiza en `AguasMirador.SharedUI` a través de `agente-aguasmirador-front` / `agente-frontend-maui` siguiendo `FRONTEND_SHAREDUI_MAUI.md`.

---

## Módulo: Inteligencia Comercial (Dashboard Ejecutivo) — datos reales TAMIA

- **Fecha:** 2026-12-10 (`America/Mexico_City`)
- **Estado:** `ui-lista`
- **Entrada UX:** Inicio → **Abrir dashboard** → workspace **Inteligencia Comercial**
- **Componente raíz:** `AguasMirador.PWA/Modules/DashboardInteligencia/PageDashboardInteligencia.razor`
- **API:** `api/DashboardInteligencia/PostGet*` · sync Handy en panel superior

### Shell / UX global (Fase 0)

- Sync Handy compacto + diálogo de configuración.
- **Filtro global** (`DashboardFiltroBar`): periodo / ruta / vendedor compartido por todos los tabs.
- Volumen siempre en **unidades** (`SUM dcCantidad`), nunca litros.
- KPI **Unidades por pedido** (`PROM_UNIDADES`); **META** se oculta si no hay MetaVenta.
- Resumen ejecutivo **local** (sin LLM) + alertas locales si `TAMIA.Alerta` está vacío.

### Tabs / datos

| Tab | Fuente | Estado UI |
|-----|--------|-----------|
| **1. Estado General** | `spGetDashboardEstadoGeneral` | KPIs reales + narrativa local + alertas locales/SP |
| **2. Análisis de Mercado** | `spGetMetricasMercadoYMerma` | Sabor **+ presentación** separados (unidades); clic → detalle producto |
| **3. Desempeño Rutas** | `spGetDesempenoVendedoresRutas` | Ranking; clic fila → detalle ruta/productos/tickets; sin km/cobranza |
| **4. Clientes y Crecimiento** | `spGetClientesCrecimiento` + `spGetClientesPareto` | Pareto 20 en 20 (`Siguientes 20`); riesgo clic → historial |
| **5. Bitácora IA** | sin AnalisisIACache | Vacío real hasta worker LLM |

### Drill-downs (Fase 1) — aplicados en Engrama

| Endpoint | SP | UI |
|----------|----|----|
| `PostGetProductoDetalle` | `TAMIA.spGetProductoDetalle` | `ProductoDetalleDialog` |
| `PostGetRutaDetalle` | `TAMIA.spGetRutaDetalle` | `RutaDetalleDialog` |
| `PostGetPedidoTicket` | `TAMIA.spGetPedidoTicket` | `PedidoTicketDialog` |
| `PostGetClienteDetalle` | `TAMIA.spGetClienteDetalle` | `ClienteDetalleDialog` |
| `PostGetMotivoSinVentaDetalle` | `TAMIA.spGetMotivoSinVentaDetalle` (`18_…`) | `MotivoSinVentaDetalleDialog` (clic en Motivos sin venta) |
| `PostGetClientesPareto` | `TAMIA.spGetClientesPareto` (`20_…`) | Botón **Siguientes 20** en Pareto (append hasta recorrer todos) |

Script: `database/17_dashboard_detalles_y_kpis.sql` + `18_spGetMotivoSinVentaDetalle.sql` + `20_spGetClientesPareto.sql` (**ya aplicados** en Engrama/TAMIA).

### Forma de datos

- Unidades = piezas Handy; Share `dcLitros` = unidades por contrato histórico.
- Ceros estructurales intactos: paymentLog, ullage/return sin tipar, VisitaProgramada, km.
- Default periodo: **Últimos 30 días**.

### Archivos tocados

- `database/17_dashboard_detalles_y_kpis.sql`
- Share: DTOs detalle + `DashboardDetalleRow` + `ClientesCrecimientoRow.iIdEntidad`
- API: entities/repo/domain/controller `PostGetProductoDetalle|RutaDetalle|PedidoTicket|ClienteDetalle`
- PWA: filtro global, tabs 1–4, dialogs detalle, `DashboardApiService` (narrativa/alertas/PROM_UNIDADES)
- `docs/agentes/handoff-ui.md`

### Pendientes para el coordinador

- Documentación técnica SP/contratos y manual de usuario (incl. drill-downs).
- E2E: filtro global + abrir producto/ruta/cliente/ticket.
- Worker LLM (`AnalisisIACache`) cuando el Proyecto lo habilite — hoy narrativa local.
- Cuando Handy entregue paymentLog / motivos tipados / programadas: reintroducir Cobranza/Merma/cumplimiento.

### Notas

- Botón **(i)** en KPIs y bloques.
- Copiloto MCP chat fuera de alcance.

---

## Módulo: Rediseño Visual PWA — Identidad «El Mirador®»

- **Fecha:** 2026-12-07 (`America/Mexico_City`)
- **Estado:** `ui-lista`
- **Referencia visual:** `D:\Proyectos\landing-mirador-prod` (paleta Naranja Mirador `#F27A1A`, Tinta `#121212`, Jamaica `#C23B4A`, Limón Chía `#5E9E28`, Horchata `#C4A15A`, Rompope `#D99B00`; fuentes `Archivo Black`, `Manrope` e `IBM Plex Mono`).
- **Rutas y superficies actualizadas:**
  - `/` (`Pages/Index.razor`): Hero ejecutivo con vitrina de sabores (`horchata-duo.webp`, `jamaica-duo.webp`, `limon-chia-duo.webp`), chips de marca y tarjetas Bento de módulos con orbes circulares.
  - Layout global (`Shared/MainLayout.razor`, `Shared/Workspace/ToolbarSuperior.razor`, `Shared/Common/Loading.razor`): AppBar traslúcida estilo cristal con logotipo circular oficial `logo-el-mirador.png`, navegación en píldoras, retorno rápido a Inicio sin perder pestañas abiertas y menú móvil renovado.
  - `/guia-engrama-core` (`Pages/GuiaEngramaCore.razor`): Encabezado de marca, bloques de código oscuros y listado con iconografía redondeada.
  - Workspace **Inteligencia Comercial** y **Catálogo Test Table** (`Modules/DashboardInteligencia/**`, `Modules/TestModule/**`): Migración integral de `Icons.Material.Filled.*` a `Icons.Material.Rounded.*`, iconos circulares (`.icon-orb`, `.kpi-icon-orb`, `.mirador-circle-btn`), botones y filtros tipo píldora (`border-radius: 999px`) y paletas de gráficas MudBlazor alineadas a la marca.

### Estados de UI cubiertos

- Loader inicial WASM con anillo de progreso naranja y logotipo circular de **El Mirador®**.
- Estados de carga (`Loading`, `MudProgressCircular`, `MudProgressLinear`), estados vacíos, alertas abiertas/atendidas, estados de API key Handy y modos CRUD (`Alta`, `Edicion`, `Lectura`).

### Forma de datos

- Sin cambios en contratos de `AguasMirador.Share`, controladores de `AguasMirador.API` ni procedimientos almacenados; se conservan intactos los flujos reales de sincronización Handy y lectura de SPs en tabs 1–3 y los datos de negocio HORECA en tabs 4–5.

### Archivos tocados

- `AguasMirador.PWA/wwwroot/img/logo-el-mirador.png`
- `AguasMirador.PWA/wwwroot/img/horchata-duo.webp`
- `AguasMirador.PWA/wwwroot/img/jamaica-duo.webp`
- `AguasMirador.PWA/wwwroot/img/limon-chia-duo.webp`
- `AguasMirador.PWA/wwwroot/index.html`
- `AguasMirador.PWA/wwwroot/manifest.json`
- `AguasMirador.PWA/wwwroot/css/app.css`
- `AguasMirador.PWA/Shared/MainLayout.razor`
- `AguasMirador.PWA/Shared/Common/Loading.razor`
- `AguasMirador.PWA/Shared/Workspace/ToolbarSuperior.razor`
- `AguasMirador.PWA/Pages/Index.razor`
- `AguasMirador.PWA/Pages/GuiaEngramaCore.razor`
- `AguasMirador.PWA/Modules/DashboardInteligencia/**`
- `AguasMirador.PWA/Modules/TestModule/**`
- `docs/agentes/handoff-ui.md`
- `docs/agentes/README.md`

### Pendientes para el coordinador

- Revisión visual de la nueva identidad gráfica **El Mirador®** en el backoffice PWA.
- Actualización de capturas del manual de usuario y pruebas visuales E2E cuando se integren los tabs 4 y 5 a backend.

---

## Módulo: Distribuidores y Rutas (Full-Stack Operativo + Mapa Leaflet)

- **Fecha:** 2026-12-14 (`America/Mexico_City`)
- **Estado:** `ui-lista` (Full-Stack conectado a datos reales en `[TAMIA]`)
- **Rutas y accesos UX:**
  - Layout fluido de ancho completo (`MaxWidth.False` en `MainLayout.razor`, `Index.razor` y `width: 100%` en `.dashboard-inteligencia`) para aprovechar toda la pantalla sin márgenes laterales desperdiciados.
  - Botón flotante fijo **Módulos** sin animación de rebote en esquina inferior derecha (`MainLayout.razor` → `ModalMenuHub.razor` con Frosted Glassmorphism traslúcido, `backdrop-filter: blur(28px)`, fondo desenfocado `.mirador-hub-backdrop` y espaciado amplio).
  - Barra superior minimalista (`MainLayout.razor`) → únicamente **Inicio** y **Espacio activo (N)** (sin enlaces demo/documentación en el front).
  - Portada (`Pages/Index.razor`) → sello **AGUAS FRESCAS · SANTIAGO PAPASQUIARO · BACKOFFICE** y tarjetas Bento operativas (**Inteligencia Comercial** y **Distribuidores y Rutas**).
  - Ruta directa: `/distribuidores-rutas` (`Modules/DistribuidoresRutas/PageDistribuidoresRutas.razor`)

### Vistas y estados de UI

1. **Catálogo de Distribuidores (`PageDistribuidoresRutas.razor`):**
   - Buscador por nombre/zona, selector de periodo (*Hoy*, *Semana*, *Este mes*, *Últimos 30d*, *Rango personalizado*), franja resumen del equipo y tarjetas Bento por distribuidor (incluye `Usuario móvil` y `Admin / Ruta` — Jonathan Mora).
   - Muestra zonas atendidas, cantidad de rutas habituales (`Zona × Día`), clientes en cartera titular, venta + variación %, litros corregidos (`500 ml = 0.5 L`), unidades, cobertura de cartera % y efectividad de visita %.
2. **Vista de Detalle del Distribuidor Modularizada por Sub-Tabs (`DistribuidorDetalleView.razor` + `.cs`):**
   - Al hacer clic en un distribuidor del catálogo, se abre una **pestaña propia de Workspace** (`EntityId = "distribuidor-{iIdUsuario}"`, `InicialesMovil = "JM" / "AM" / "DA" / "AA"`) conservando abierta la pestaña **Distribuidores y Rutas** (catálogo).
   - **Organización en 3 Sub-Tabs con carga ligera bajo demanda (`.razor` + `.razor.cs`):**
     - `TabGeneral.razor` + `.cs`: 4 KPIs ejecutivos y desglose de **Sabores y presentaciones vendidas** (`1 L` vs. `500 ml`).
     - `TabRutaDistribucion.razor` + `.cs`: Selector de *Rutas habituales (`Zona × Día`)* y *Corrida por fecha*, itinerario secuencial `#1..#N` y mapa interactivo Leaflet (`RutaMapaLeaflet.razor` + `wwwroot/js/mirador-map.js` con OpenStreetMap + Carreteras/Satélite Esri sin API key).
     - `TabCarteraClientes.razor` + `.cs`: Tabla buscable y filtrable bajo demanda con semáforos, WhatsApp, estatus GPS e historial de pedidos (`ClienteDetalleDialog`).
3. **Responsividad Móvil Integral PWA (`MainLayout.razor`, `PageDashboardInteligencia.razor`, `app.css`):**
   - **Tabs en móvil (`< 768px`):** Las pestañas ocultan el título largo y muestran **únicamente el icono redondo** en módulos generales, o **las iniciales en monograma circular (`JM`, `AM`, `DA`, `AA`)** en pestañas de detalle.
   - Tiras de filtros/rutas con desplazamiento táctil horizontal, tablas apiladas tipo tarjeta en teléfonos (`< 600px`), alturas de mapa/lista adaptadas a móvil y márgenes optimizados.

### Backend y Base de Datos aplicados (`[TAMIA]`)

- **Script SQL ejecutado:** `database/21_distribuidores_y_rutas.sql`
  - Normalización de `TAMIA.ProductoAtributo` (`1/2L` → `500 ml` / `0.50 L`; `1L` → `1.00 L`; `A1/4 L` → `Caja 1/4 L` / `3.00 L`) y corrección del parser en `HandySyncOrchestrator.InferProductoAtributos`.
  - `TAMIA.spGetDistribuidoresResumen`
  - `TAMIA.spGetDistribuidorPerfil`
  - `TAMIA.spGetDistribuidorRutaItinerario`
  - `TAMIA.spGetDistribuidorCartera`
- **Endpoints API (`DistribuidoresRutasController`):**
  - `POST api/DistribuidoresRutas/PostGetResumen`
  - `POST api/DistribuidoresRutas/PostGetPerfil`
  - `POST api/DistribuidoresRutas/PostGetItinerario`
  - `POST api/DistribuidoresRutas/PostGetCartera`

### Archivos tocados

- `database/21_distribuidores_y_rutas.sql`
- `AguasMirador/BaseDatos/ScritpCompleto.sql`
- `AguasMirador/AguasMirador.Share/DtoModels/DistribuidoresRutas/**`
- `AguasMirador/AguasMirador.Share/Objects/DistribuidoresRutas/**`
- `AguasMirador/AguasMirador.API/EngramaLevels/Infrastructure/Entity/spGetDistribuidor*.cs`
- `AguasMirador/AguasMirador.API/EngramaLevels/Infrastructure/Interfaces/IDistribuidoresRutasRepository.cs`
- `AguasMirador/AguasMirador.API/EngramaLevels/Infrastructure/Repository/DistribuidoresRutasRepository.cs`
- `AguasMirador/AguasMirador.API/EngramaLevels/Domain/Interfaces/IDistribuidoresRutasDomain.cs`
- `AguasMirador/AguasMirador.API/EngramaLevels/Domain/Core/DistribuidoresRutasDomain.cs`
- `AguasMirador/AguasMirador.API/Controllers/DistribuidoresRutasController.cs`
- `AguasMirador/AguasMirador.API/Services/Handy/HandySyncOrchestrator.cs`
- `AguasMirador/AguasMirador.API/Program.cs`
- `AguasMirador/AguasMirador.PWA/Modules/DistribuidoresRutas/**`
- `AguasMirador/AguasMirador.PWA/wwwroot/js/mirador-map.js`
- `AguasMirador/AguasMirador.PWA/wwwroot/index.html`
- `AguasMirador/AguasMirador.PWA/wwwroot/css/app.css`
- `AguasMirador/AguasMirador.PWA/Pages/Index.razor`
- `AguasMirador/AguasMirador.PWA/Shared/MainLayout.razor`
- `AguasMirador/AguasMirador.PWA/Shared/Common/ModalMenuHub.razor`
- `AguasMirador/AguasMirador.PWA/Shared/Workspace/WorkspaceService.cs`

### Pendientes para el coordinador

- Documentación técnica y manual de usuario del módulo **Distribuidores y Rutas**.
- Pruebas E2E del flujo Catálogo → Perfil → Selección de Ruta / Replay → Mapa Leaflet → Historial de Pedidos.
