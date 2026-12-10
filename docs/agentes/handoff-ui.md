# Handoff UI — AguasMirador

- **Esquema SQL Oficial:** `TAIMA` (pruebas; catálogo Engrama)
- **Arquitectura:** `PlantillaPWA` (`.Share` + `.API` + `.PWA` Admin)
- **Puertos Locales:** API `5320` | Admin PWA `5321`
- **Regla Frontend:** Todo cambio de pantalla cliente/móvil se realiza en `AguasMirador.SharedUI` a través de `agente-aguasmirador-front` / `agente-frontend-maui` siguiendo `FRONTEND_SHAREDUI_MAUI.md`.

---

## Módulo: Inteligencia Comercial (Dashboard Ejecutivo) — mock UI

- **Fecha:** 2026-12-04 (`America/Mexico_City`)
- **Estado:** `ui-lista` (solo front mock; sin API/SP reales)
- **Entrada UX:** Inicio → tarjeta **Abrir dashboard** → workspace tab **Inteligencia Comercial**
- **Componente raíz:** `AguasMirador.PWA/Modules/DashboardInteligencia/PageDashboardInteligencia.razor`

### Tabs / rutas de UI

| Tab | Contenido |
|-----|-----------|
| **1. Estado General** | Periodo + filtros; chip frescura sync Handy; 9 KPIs (venta neta, litros, cobranza/cartera, devolución, merma, efectividad, ticket, fill rate, meta); serie venta/devolución/merma; barras por ruta; narrativa IA; alertas atendibles |
| **2. Análisis de Mercado** | Horizonte; oportunidades temporada/insumos/clima; litros por sabor con merma+devolución; diagnósticos; **pronóstico 7 días**; precios insumos; plan con aprobar/descartar; historial de estudios + fuentes |
| **3. Desempeño Rutas** | Ranking con meta, km, geocerca, merma/dev; motivos sin venta; vista individual con top clientes y dejaron de comprar; coaching IA |
| **4. Clientes y Crecimiento** | KPIs activos/nuevos/riesgo/perdidos; pareto; venta por segmento y zona; lista accionable en riesgo; cohortes de retención |
| **5. Bitácora IA** | Historial análisis (útil/no útil), costo IA del mes, recomendaciones con impacto, récords del negocio |

### Forma de datos (mock, no lorem)

Campos reales de negocio: venta neta vs bruta, litros, fill rate, merma (`ullage`) vs devolución (`return`), cartera vencida, metas, km, geocerca, estados de cliente (`Activo`/`EnRiesgo`/`Perdido`), estados de alerta/recomendación, costo tokens mock.

Servicio: `MockDashboardService` (estado en memoria para alertas, acciones y feedback IA).

### Archivos tocados

- `AguasMirador.PWA/Modules/DashboardInteligencia/**`
- `AguasMirador.PWA/Pages/Index.razor`
- `AguasMirador.PWA/Program.cs`
- `AguasMirador.PWA/Shared/MainLayout.razor`
- `AguasMirador.PWA/wwwroot/css/app.css`
- `AguasMirador.PWA/_Imports.razor`
- `docs/agentes/handoff-ui.md`

### Pendientes para el coordinador

- Documentación técnica de contratos `spGet*` / tablas `[TAIMA]` (plan Handy).
- Manual de usuario del dashboard.
- Pruebas E2E cuando deje de ser mock.
- **No avanzar backend** hasta orden del Proyecto tras `ui-lista`.

### Notas

- Fase 1 UI: lo que Handy no tiene (análisis, IA, crecimiento, récords).
- Copiloto MCP chat queda fuera de este mock.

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
