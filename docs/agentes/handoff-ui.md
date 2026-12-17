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


---

## Módulo: Clientes — Galería y Expediente Comercial (Full-Stack Operativo + Mapa Leaflet)

- **Fecha:** 2026-12-14 (`America/Mexico_City`)
- **Estado:** `ui-lista` (Full-Stack conectado a los 429+ clientes reales en `[TAMIA]`)
- **Rutas y accesos UX:**
  - Botón flotante fijo **Módulos** (`MainLayout.razor` → `ModalMenuHub.razor`) → tarjeta **Clientes**
  - Portada (`Pages/Index.razor`) → botón en Hero y tarjeta Bento **Clientes** → Workspace tab (`EntityId = "clientes-catalogo"`)
  - Puente desde **Distribuidores y Rutas** (`TabCarteraClientes.razor`) → botón **Abrir expediente completo** → abre pestaña individual del cliente (`EntityId = "cliente-{iIdCliente}"`)
  - Puente inverso desde el **Expediente del Cliente** (`TabClienteGeneral.razor`) → botón **Ver ruta de {Repartidor}** → abre pestaña individual del distribuidor (`EntityId = "distribuidor-{iIdUsuario}"`)
  - Ruta directa: `/clientes` (`Modules/Clientes/PageClientes.razor`)

### Vistas y estados de UI

1. **Galería / Directorio de Clientes (`PageClientes.razor` + `.cs`):**
   - Alternador **Vista Galería (Cards 4 columnas en monitores amplios)** vs. **Vista Lista Compacta (`MudTable`)**, con paginación fluida en servidor (`24 / 48 / 96` por página).
   - Píldoras interactivas de conteo en vivo (*Todos*, *En crecimiento*, *Estables*, *Bajando consumo*, *En riesgo / Inactivos*, *Nuevos*, *Sin giro*).
   - Buscador multicampo (*nombre, encargado, código Handy, dirección, ciudad, zona, teléfono*) y filtros combinados por **Repartidor**, **Día de visita (`Lunes..Domingo`)**, **Giro comercial**, **Zona** y **Ordenamiento**.
   - Cada tarjeta muestra monograma de iniciales, giro comercial, chip de tendencia **sin falsos ceros**, dirección/zona, repartidor titular (`+ Compartido`), puntos visuales `L M X J V S D`, venta/litros del periodo, última compra + días transcurridos y acceso rápido a WhatsApp.
2. **Expediente Completo del Cliente en Pestaña Propia (`ClienteExpedienteView.razor` + `.cs`):**
   - Se abre en su propia `WorkspaceTab` (`EntityId = "cliente-{iIdCliente}"`, con iniciales en móvil) conservando abierto el catálogo de **Clientes**.
   - **Organizado en 3 Sub-Tabs ligeros bajo demanda (`KeepPanelsAlive="false"`, iconos solos en móvil `< 768px`):**
     - `TabClienteGeneral.razor` + `.cs`: Ficha comercial completa (contacto, comentario Handy `$.comments`, WhatsApp, dirección, crédito/saldo), **editor rápido de Giro Comercial** (catálogo sugerido HORECA + giro libre guardado en `TAMIA.ClienteSegmento` sin ser pisado por Sincronizar Handy), logística de atención (repartidor titular y secundarios, matriz `L..D` de frecuencia real, efectividad de visitas y motivos `ResultadoVisita`) y **Mapa Leaflet individual** (`ClienteMapaLeaflet.razor` con OpenStreetMap + Carreteras/Satélite Esri sin API key, botón *Cómo llegar* en Google Maps y aviso *"Ubicación GPS no registrada"* si faltan coordenadas).
     - `TabClienteEstadisticas.razor` + `.cs`: Selector de periodo (*Últimos 30d, Trimestre, Año, Histórico completo, Personalizado*) y agrupación (*Día, Semana, Mes*), 4 KPIs (Total `$` + variación `%` sin falsos ceros, Litros y unidades, Pedidos y ticket prom. `$`/L/uds, **Ciclo promedio de recompra en días vs. días desde última compra**), gráfica interactiva `MudChart` (`$` o `Litros`) y **Detector de cambios en sabores/presentaciones** (*Dejó de pedir, Bajó, Subió, Nuevo sabor, Igual*).
     - `TabClienteHistorial.razor` + `.cs`: Ranking de sabores y presentaciones separados (`1 L` vs. `500 ml` vs. `Caja 1/4 L`), historial cronológico de pedidos con resumen de mercancía inline y apertura del ticket desglosado (`PedidoTicketDialog`), más bitácora de visitas sin venta.

### Backend y Base de Datos aplicados (`[TAMIA]`)

- **Script SQL ejecutado y verificado en vivo:** `database/22_modulo_clientes.sql`
  - `TAMIA.spGetClientesGaleria`
  - `TAMIA.spGetClienteExpediente`
  - `TAMIA.spGetClienteEvolucionYMix`
  - `TAMIA.spGetClienteHistorial`
  - `TAMIA.spSaveClienteGiro` (upsert en `TAMIA.ClienteSegmento`)
- **Endpoints API (`ClientesController`):**
  - `POST api/Clientes/PostGetGaleria`
  - `POST api/Clientes/PostGetExpediente`
  - `POST api/Clientes/PostGetEvolucionYMix`
  - `POST api/Clientes/PostGetHistorial`
  - `POST api/Clientes/PostSaveGiro`

### Archivos tocados

- `database/22_modulo_clientes.sql`
- `AguasMirador/BaseDatos/ScritpCompleto.sql`
- `AguasMirador/AguasMirador.Share/DtoModels/Clientes/**`
- `AguasMirador/AguasMirador.Share/Objects/Clientes/**`
- `AguasMirador/AguasMirador.API/EngramaLevels/Infrastructure/Entity/sp*Cliente*.cs`
- `AguasMirador/AguasMirador.API/EngramaLevels/Infrastructure/Interfaces/IClientesRepository.cs`
- `AguasMirador/AguasMirador.API/EngramaLevels/Infrastructure/Repository/ClientesRepository.cs`
- `AguasMirador/AguasMirador.API/EngramaLevels/Domain/Interfaces/IClientesDomain.cs`
- `AguasMirador/AguasMirador.API/EngramaLevels/Domain/Core/ClientesDomain.cs`
- `AguasMirador/AguasMirador.API/Controllers/ClientesController.cs`
- `AguasMirador/AguasMirador.API/Program.cs`
- `AguasMirador/AguasMirador.PWA/Modules/Clientes/**`
- `AguasMirador/AguasMirador.PWA/Modules/DistribuidoresRutas/Components/TabCarteraClientes.razor*`
- `AguasMirador/AguasMirador.PWA/Shared/Common/ModalMenuHub.razor`
- `AguasMirador/AguasMirador.PWA/Shared/Workspace/WorkspaceService.cs`
- `AguasMirador/AguasMirador.PWA/Shared/MainLayout.razor`
- `AguasMirador/AguasMirador.PWA/Pages/Index.razor`
- `AguasMirador/AguasMirador.PWA/wwwroot/js/mirador-map.js`
- `AguasMirador/AguasMirador.PWA/wwwroot/css/app.css`

### Pendientes para el coordinador

- Documentación técnica de contratos/SPs y manual de usuario del módulo **Clientes (Galería y Expediente Comercial)**.
- Pruebas E2E del flujo Galería → Filtros (Tendencia / Sin giro / Día de visita) → Expediente en nueva pestaña → Edición de Giro → Evolución y Detector de cambios → Ticket de pedido.


---

## Módulo Transversal: Exportación Ejecutiva PDF / Excel y Envío por Correo en Barra de Acciones

- **Fecha:** 2026-12-14 (`America/Mexico_City`)
- **Estado:** `ui-lista` (Full-Stack operativo: descarga directa 1 clic de PDF y Excel + flujo de correo preparado)
- **Ubicación UX:** Barra de acciones superior del Workspace (`Shared/Workspace/ToolbarSuperior.razor`) sincronizada automáticamente al cambiar de pestaña (`MainLayout.razor` → `EngramaWorkspaceComponent.RefreshToolbarMenu()`). En móvil (`< 768px`) los botones se compactan a solo icono con tooltip.

### Botones en la Barra de Acciones (habilitados en los 5 módulos)

1. **Descargar PDF (1 clic):** Genera documento PDF editorial con `QuestPDF`, logotipo oficial `logo-el-mirador.png`, paleta `#F27A1A` / `#121212`, tarjetas KPI, barras visuales, semáforos y numeración de páginas.
2. **Descargar Excel (1 clic):** Genera libro `.xlsx` multi-hoja con `ClosedXML`, encabezados de marca, tarjetas KPI en celdas, autofiltros, formato moneda/litros/porcentajes, semáforos de color y filas de totales.
3. **Enviar correo:** Abre `EnviarReporteCorreoDialog.razor` (Frosted Glassmorphism) con destinatarios, asunto autogenerado, selección de adjuntos (`PDF + Excel`, `Solo PDF`, `Solo Excel`) y mensaje opcional conectado a `POST api/Reportes/PostEnviarCorreo` (`SmtpReporteEmailService`, listo para activarse al configurar `ReportesSmtp` en `appsettings` o variables de entorno).

### Reportes disponibles según la pestaña activa

- **Expediente Individual por Cliente (`CLIENTE_EXPEDIENTE`):** Ficha comercial, logística, matriz semanal `L..D`, evolución temporal, detector de cambios por sabor/presentación e historial de pedidos.
- **Reporte General de Cartera de Clientes (`CLIENTES_GALERIA`):** Respeta todos los filtros activos en la galería + hoja dedicada **Atención y Rescate** para clientes en riesgo o bajando consumo.
- **Detalle de Distribuidor y Hoja de Ruta (`DISTRIBUIDOR_DETALLE`):** KPIs, sabores vendidos, **Hoja de Ruta secuencial `#1..#N`** y cartera asignada.
- **Consolidado de Distribuidores y Rutas (`DISTRIBUIDORES_RESUMEN`):** Comparativo completo del equipo comercial en campo.
- **Reporte Ejecutivo de Inteligencia Comercial (`DASHBOARD_EJECUTIVO`):** KPIs de estado general, serie diaria, ranking de sabores, desempeño por vendedor y top clientes Pareto.

### Endpoints API (`ReportesController`)

- `POST api/Reportes/PostGenerar`
- `POST api/Reportes/PostEnviarCorreo`

### Archivos tocados

- `AguasMirador/AguasMirador.API/AguasMirador.API.csproj` (`QuestPDF 2026.9.2`, `ClosedXML 0.105.1`, `Assets/logo-el-mirador.png`)
- `AguasMirador/AguasMirador.Share/DtoModels/Reportes/**`
- `AguasMirador/AguasMirador.Share/Objects/Reportes/**`
- `AguasMirador/AguasMirador.API/Services/Reportes/**`
- `AguasMirador/AguasMirador.API/EngramaLevels/Domain/Interfaces/IReportesDomain.cs`
- `AguasMirador/AguasMirador.API/EngramaLevels/Domain/Core/ReportesDomain.cs`
- `AguasMirador/AguasMirador.API/Controllers/ReportesController.cs`
- `AguasMirador/AguasMirador.API/Program.cs`
- `AguasMirador/AguasMirador.PWA/Shared/Reportes/**`
- `AguasMirador/AguasMirador.PWA/Shared/Workspace/ToolbarSuperior.razor`
- `AguasMirador/AguasMirador.PWA/Shared/Workspace/EngramaWorkspaceComponent.cs`
- `AguasMirador/AguasMirador.PWA/Shared/Workspace/WorkspaceTab.cs`
- `AguasMirador/AguasMirador.PWA/Shared/MainLayout.razor`
- `AguasMirador/AguasMirador.PWA/Modules/Clientes/**`
- `AguasMirador/AguasMirador.PWA/Modules/DistribuidoresRutas/**`
- `AguasMirador/AguasMirador.PWA/Modules/DashboardInteligencia/PageDashboardInteligencia.razor`
- `AguasMirador/AguasMirador.PWA/wwwroot/index.html`
- `AguasMirador/AguasMirador.PWA/wwwroot/css/app.css`

---

## Segunda Fase (Sección 8 de `PLAN-MAESTRO-002`) — Reemplazo Total de Handy 10x: UI Completa con Mocks Interconectados + Contratos Playwright E2E (Cero Backend / Cero SQL)

- **Fecha:** 2026-12-16 (`America/Mexico_City`)
- **Estado:** `ui-lista` (7 módulos nuevos + barra transversal YoY navegables de punta a punta con estado compartido en memoria `MiradorOperacionMockService`, **0 cambios** en `TAMIA`, `AguasMirador.API` ni `AguasMirador.Share`)
- **Suite E2E Contrato (`Test Proyecto/PruebasE2E/aguas-mirador/`):** Proyecto Playwright `aguas-mirador` (`http://localhost:5321`) registrado en `playwright.config.ts` y `ConectaE2E.Admin`.

### Módulos, Rutas, Estados de UI y Contratos Playwright

1. **Módulo 1 — Administración, Catálogos Maestros y Gobierno Móvil (`/administracion-operativa`, `EntityId = "administracion-operativa"`):**
   - **Sub-tabs:** *Usuarios y Roles RBAC* (`ADMIN`, `SUPERVISOR`, `ALMACEN_LIQUIDADOR`, `REPARTIDOR`, PIN móvil de 4 dígitos), *Camiones y Unidades* (`CAM-01..04`), *Zonas (11 reales de Durango)* con modo Sierra Offline, *Productos y Precios LP003* (19 SKUs saneados sin `$0.00`, bandera Base Láctea y días de anaquel), *Motivos de No Venta / Devolución (`return`) / Merma (`ullage`)* y *Panel Modular de Reglas App Móvil* (Geocerca urbana `20 m` / sierra `65 m`, bloqueo de `Fake GPS`, horario GPS 2do plano, evidencias obligatorias y alertas de refrigeradores).
   - **Estados UI:** `Datos Mock`, `Vacío` (`?escenario=vacio`), `Error` con botón de reintento (`?escenario=error`) y validaciones de formulario.
   - **Contrato E2E:** `aguas-mirador/01-administracion-operativa.spec.ts` (`ADM-01`..`ADM-04`).

2. **Módulo 2 — Almacén / Cámara Fría, Despacho de Cargas a Camiones y Liquidación Ciega (`/almacen-cargas`, `EntityId = "almacen-cargas"`):**
   - **Sub-tabs:** *Cámara Fría y Kardex FEFO* (alertas de lotes lácteos `<= 4d`, entradas/ajustes/bajas), *Despacho de Cargas a Camiones* (validación contra stock disponible, prellenado de sugerencia IA y envío Push en estatus `NOTIFICADA` hacia la App Móvil) y *Corte y Liquidación Ciega* (conciliación física de botellas sanas + envases merma + arqueo de efectivo/transferencias/crédito con emisión de folio `LIQ-*`).
   - **Contrato E2E:** `aguas-mirador/02-almacen-cargas-liquidacion.spec.ts` (`ALM-01`..`ALM-04`).

3. **Módulo 3 — App Móvil del Repartidor `.NET MAUI` Preview (`/app-movil`, `EntityId = "app-movil-repartidor"`):**
   - **Simulador de entorno en vivo:** Selector de repartidor, distancia GPS (`12 m`, `24 m` techo lámina, `85 m` fuera de geocerca), switch *Fake GPS (`Mock Location`)* y switch *Modo Sierra Sin Red (`Offline SQLite Outbox`)*.
   - **Vistas táctiles:** *1. Semáforo nativo y Aceptación/Observación de Carga*, *2. Hoja de Ruta `#1..#N` y Alta de Prospecto en Calle* (que al registrar su 1ra venta se promueve automáticamente a `CLIENTE DIRECTO`), *3. Ejecución de Visita* (Check-in GPS, Autoventa, Devolución/Merma exigiendo foto, Visita Sin Venta con motivo obligatorio, PIN Crédito 6 dígitos, Censo de Frío, Solicitud de Refrigerador con foto del espacio y Bitácora Fotográfica de Refrigerador QR) y *4. Sincronización de Cola SQLite Offline*.
   - **Contrato E2E (Viewport móvil `412×915`):** `aguas-mirador/03-app-movil-repartidor.spec.ts` (`MOV-01`..`MOV-04`).

4. **Módulo 4 — Optimizador Inteligente de Rutas (`#1..#N`) y Monitor GPS en Vivo (`/optimizador-rutas`, `EntityId = "optimizador-rutas"`):**
   - **Sub-tabs:** *Optimizador de Secuencia TSP 2-Opt* (calcula km y minutos ahorrados desde Planta El Mirador, respeta candados de ventana horaria, reordena pines en `RutaMapaLeaflet` y publica al celular del chofer) y *Monitor GPS de Camiones en Tiempo Real* (batería, velocidad, avance y bandeja de alertas antifraude/geocerca).
   - **Contrato E2E:** `aguas-mirador/04-optimizador-rutas-gps.spec.ts` (`RUT-01`..`RUT-03`).

5. **Módulo 5 — Crédito, Cobranza, Migración de Libreta Inicial y PIN Offline (`/credito-cobranza`, `EntityId = "credito-cobranza"`):**
   - **Sub-tabs:** *Cartera, Límites y Abonos* (validación de abono contra saldo vivo y emisión de recibo `REC-*`), *Asistente de Carga de Saldos Iniciales (Libreta)* y *Generador de PIN Offline de 6 Dígitos* para autorizar pedidos por teléfono en zonas sin señal.
   - **Contrato E2E:** `aguas-mirador/05-credito-cobranza.spec.ts` (`CRE-01`..`CRE-03`).

6. **Módulo 6 — Planificación Diaria de Producción con IA + Clima + Cámara Fría (`/produccion-ia`, `EntityId = "produccion-ia"`):**
   - **Flujos:** Simulador climático de Durango (*Calor 31.5°C*, *Templado 24°C*, *Frente Frío / Lluvia 15.5°C*), matriz de los 19 SKUs descontando existencias reales de Cámara Fría, edición manual por Jefe de Planta, aprobación de orden e ingreso de producción terminada a Cámara Fría.
   - **Contrato E2E:** `aguas-mirador/06-produccion-ia.spec.ts` (`PRD-01`..`PRD-02`).

7. **Módulo 7 — Activos en Comodato (Refrigeradores y Hieleras) + Comparativa Anual Transversal `YoY` (`/activos-comodato`, `EntityId = "activos-comodato"`):**
   - **Sub-tabs:** *Padrón QR (`MIR-REF-*`) y Alertas de Rescate `>14d` sin compra*, *Bandeja de Solicitudes y Cotizaciones desde Campo* (foto del espacio, enlace directo a WhatsApp y aprobación asignando equipo QR disponible), *Bitácora Fotográfica y Avance de Censo* y *Centro Transversal YoY (Mes vs. Mismo Mes del Año Anterior)* + componente `<ComparativaYoYBanner />` integrado en todos los módulos del PWA.
   - **Contrato E2E:** `aguas-mirador/07-comodatos-y-yoy-transversal.spec.ts` (`COM-01`..`COM-03`).

### Archivos tocados (exclusivamente Capa UI PWA + Suite E2E)

- `AguasMirador/AguasMirador.PWA/Modules/OperacionMocks/Models/MiradorOperacionMockModels.cs`
- `AguasMirador/AguasMirador.PWA/Modules/OperacionMocks/Services/MiradorOperacionMockService.cs`
- `AguasMirador/AguasMirador.PWA/Modules/OperacionMocks/Components/MockScenarioToolbar.razor`
- `AguasMirador/AguasMirador.PWA/Modules/OperacionMocks/Components/ComparativaYoYBanner.razor`
- `AguasMirador/AguasMirador.PWA/Modules/AdministracionOperativa/PageAdministracionOperativa.razor`
- `AguasMirador/AguasMirador.PWA/Modules/AlmacenCargas/PageAlmacenCargas.razor`
- `AguasMirador/AguasMirador.PWA/Modules/AppMovil/PageAppMovilRepartidor.razor`
- `AguasMirador/AguasMirador.PWA/Modules/OptimizadorRutas/PageOptimizadorRutas.razor`
- `AguasMirador/AguasMirador.PWA/Modules/CreditoCobranza/PageCreditoCobranza.razor`
- `AguasMirador/AguasMirador.PWA/Modules/ProduccionIa/PageProduccionIa.razor`
- `AguasMirador/AguasMirador.PWA/Modules/ActivosComodato/PageActivosComodato.razor`
- `AguasMirador/AguasMirador.PWA/Modules/DashboardInteligencia/PageDashboardInteligencia.razor`
- `AguasMirador/AguasMirador.PWA/Modules/DistribuidoresRutas/PageDistribuidoresRutas.razor`
- `AguasMirador/AguasMirador.PWA/Modules/Clientes/PageClientes.razor`
- `AguasMirador/AguasMirador.PWA/Pages/Index.razor`
- `AguasMirador/AguasMirador.PWA/Shared/Common/ModalMenuHub.razor`
- `AguasMirador/AguasMirador.PWA/Shared/MainLayout.razor`
- `AguasMirador/AguasMirador.PWA/Shared/Workspace/WorkspaceService.cs`
- `AguasMirador/AguasMirador.PWA/Program.cs`
- `AguasMirador/AguasMirador.PWA/_Imports.razor`
- `Test Proyecto/PruebasE2E/playwright.config.ts`
- `Test Proyecto/PruebasE2E/aguas-mirador/01..07-*.spec.ts`
- `Test Proyecto/e2e-admin/Services/PlaywrightCatalogService.cs`
- `Test Proyecto/e2e-admin/Services/EnvironmentConfigService.cs`

### Pendientes para la siguiente etapa (solo tras cierre de afinación UI con Alan)

- Afinar visualmente con Dirección cada pantalla y flujo sobre los mocks.
- Una vez congelada la UI, ejecutar Fases 1 a 8 de Backend (`TAMIA` SQL + `.Share` + `.API` + sincronización real MAUI) manteniendo en verde los **23 tests Playwright** de `aguas-mirador`.

---

## App Móvil — Triada SharedUI + Client + Mobile (mock, Android first)

- **Fecha:** 2026-12-17 (`America/Mexico_City`)
- **Estado:** `ui-lista` (scaffold + pantallas mock enriquecidas; **sin** GPS foreground real, FCM, SQLite WAL ni `MovilSync` API)
- **Estándar:** `FRONTEND_SHAREDUI_MAUI.md` — un solo cambio en SharedUI actualiza Client y Mobile
- **Puertos:** Client QA `http://localhost:5322` · API (futuro) `5320` · emulador Android `http://10.0.2.2:5320`

### Proyectos

| Proyecto | Rol | TFM |
|----------|-----|-----|
| `AguasMirador.SharedUI` | RCL: pages, layout, mock, abstracciones | net10.0 |
| `AguasMirador.Client` | Host WASM QA / Playwright viewport móvil | net10.0 · `:5322` |
| `AguasMirador.Mobile` | MAUI Blazor Hybrid Android | net10.0-android |

### Rutas SharedUI

| Ruta | Pantalla |
|------|----------|
| `/` · `/login` | PIN 4 dígitos + hint mock del PIN seleccionado |
| `/hoy` | Semáforo + aceptación/observación de carga + simulador GPS/Sierra |
| `/ruta` | Paradas `#1..#N` + prospecto + check-in geocerca |
| `/visita/{id}` | Venta / sin venta / comodato (censo, bitácora, solicitud) |
| `/cierre` | Cola offline + sync mock + cerrar sesión |

### Cerrar sesión (cambiar repartidor)

- Icono **Logout** en topbar (`data-testid="btn-logout-topbar"`) cuando hay sesión.
- También en `/cierre` → «Cerrar sesión / Cambiar repartidor».
- `MovilSessionState` es **Singleton** + `OnSessionChanged` para refrescar layout/nav al cerrar.
- Al cerrar: limpia sesión, borra `movil.session.userId` del secure storage y navega a `/login`.

### PINs mock (OperaRutaMovil)

| Usuario | Rol | PIN | Escenario seed |
|---------|-----|-----|----------------|
| Jonathan Mora | ADMIN | `1924` | Carga **CRG-03** NOTIFICADA + 4 paradas `CLI-401..404` |
| Aram Morquecho | REPARTIDOR | `4810` | Carga NOTIFICADA + ruta Centro (camino feliz default en login) |
| Dario Aguirre | REPARTIDOR | `7321` | Carga **ACEPTADA** (jornada en curso) + cola offline sierra pendiente |
| Alfredo Aguirre | REPARTIDOR | `5590` | Carga **CRG-04** NOTIFICADA + paradas Nuevo Ideal |

### Abstracciones de plataforma (stubs mock)

- `IGpsHostService`, `IConnectivityHostService`, `IEvidenceCameraService`, `ISecureStorageHostService`
- Implementaciones: `SharedUI/Platform/Mock*`

### Archivos clave

- `AguasMirador.SharedUI/DependencyInjection.cs` → `AddAguasMiradorSharedUI()` (`MovilSessionState` Singleton)
- `AguasMirador.SharedUI/Services/MiradorMovilMockService.cs` (cargas/rutas/visitas/cola offline)
- `AguasMirador.SharedUI/Layout/MainLayout.razor` (logout topbar)
- `AguasMirador.Client/Program.cs` + `App.razor` (Router → SharedUI)
- `AguasMirador.Mobile/MauiProgram.cs` + `Components/Routes.razor`

### Pendientes nativos (fuera de este handoff)

- `ForegroundService` GPS jornada, anti-mock real, FCM, SQLite outbox, cámara SkiaSharp, CORS/`api/MovilSync`
- Migrar E2E `03-app-movil-repartidor` hacia Client `:5322` cuando se congele el host QA

