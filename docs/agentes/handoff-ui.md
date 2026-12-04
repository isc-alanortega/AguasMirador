# Handoff UI — AguasMirador

- **Esquema SQL Oficial:** `AMIA`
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
| **1. Estado General** | Selector periodo (Hoy/Semana/Mes/Personalizado) + filtros Ruta/Vendedor; 6 KPIs de pulso; gráfica línea venta/devolución/periodo anterior (hora o día); barras por ruta; narrativa IA 3 viñetas; radar de alertas |
| **2. Análisis de Mercado** | Horizonte 30/90/año; botón actualizar estudio; 3 tarjetas temporada/insumos/clima; gráfica litros por sabor + lista merma/tendencia; diagnósticos cruzados; competencia; plan de acción |
| **3. Desempeño Rutas** | Filtros periodo/ruta/vendedor/ordenamiento; 4 KPIs equipo; venta vs merma; motivos sin venta; tabla comparativa; coaching IA (vista equipo o individual) |

### Forma de datos (mock, no lorem)

Campos reales de negocio simulados: montos de venta/cobranza/merma, % efectividad, visitas, tickets, geocerca, sabores (Horchata, Jamaica, Limón, Tamarindo, Rompope, Limón-Pepino), rutas Norte/Centro/Sur/Oriente, vendedores Juan Pérez / María López / Carlos Ruiz / Ana Mendoza, severidades Alta/Media/Info, semáforos Sobresaliente/En ritmo/Requiere atención.

Servicio: `MockDashboardService` (latencia artificial; sin HTTP).

### Archivos tocados

- `AguasMirador.PWA/Modules/DashboardInteligencia/**` (Models, Services, Components, Page)
- `AguasMirador.PWA/Pages/Index.razor`
- `AguasMirador.PWA/Program.cs` (DI mock)
- `AguasMirador.PWA/Shared/MainLayout.razor` (branding Aguas Mirador)
- `AguasMirador.PWA/wwwroot/css/app.css`
- `AguasMirador.PWA/_Imports.razor`
- `docs/agentes/handoff-ui.md`

### Pendientes para el coordinador

- Documentación técnica del módulo (contratos `spGet*` futuros: métricas periodo, alertas, mercado, desempeño).
- Manual de usuario del dashboard ejecutivo.
- Pruebas E2E (cuando deje de ser mock).
- **No avanzar backend** de este módulo hasta orden del Proyecto tras `ui-lista`.

### Notas

- Fase 1 UI del plan Handy → AguasMirador. Copiloto MCP chat queda fuera de este mock.
- Branding appbar: **Aguas Mirador** (antes “Engrama Template”).
