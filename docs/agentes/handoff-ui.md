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

- Documentación técnica de contratos `spGet*` / tablas `[AMIA]` (plan Handy AMIA).
- Manual de usuario del dashboard.
- Pruebas E2E cuando deje de ser mock.
- **No avanzar backend** hasta orden del Proyecto tras `ui-lista`.

### Notas

- Fase 1 UI: lo que Handy no tiene (análisis, IA, crecimiento, récords).
- Copiloto MCP chat queda fuera de este mock.
