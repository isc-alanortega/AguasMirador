# AguasMirador

Plataforma administrativa SaaS conectada a Handy API v2 con IA predictiva anti-mermas por temporada y clima, envío diario de reporte PDF matutino por correo y sistema de cobranza por módulos para Aguas Frescas El Mirador.

## Estructura del Proyecto (Ecosistema Engrama)

- `AguasMirador/AguasMirador.Share`: Contratos (`Objects` y `DtoModels`).
- `AguasMirador/AguasMirador.API`: Backend Clean Architecture Engrama (Esquema SQL `[TAMIA]`, puerto `5320`).
- `AguasMirador/AguasMirador.PWA`: Portal Administrativo Backoffice (puerto `5321`).
- `AguasMirador/AguasMirador.SharedUI`: UI compartida app móvil (RCL Blazor).
- `AguasMirador/AguasMirador.Client`: Host WASM QA del móvil mock (puerto `5322`).
- `AguasMirador/AguasMirador.Mobile`: MAUI Blazor Hybrid (Android first).

## Cómo probar la app móvil (mock)

1. Abrir `AguasMirador/AguasMirador.sln` en Visual Studio.
2. Iniciar **AguasMirador.Client** (F5 / Ctrl+F5).
3. Abrir `http://localhost:5322`.
4. Cerrar sesión: icono Logout en la topbar (o Sync → Cerrar sesión).

### PINs mock (solo QA)

| Usuario | PIN | Escenario |
|---------|-----|-----------|
| Jonathan Mora | `1924` | Carga CRG-03 + 4 paradas |
| Aram Morquecho | `4810` | Camino feliz (default en login) |
| Dario Aguirre | `7321` | Jornada en curso + cola offline |
| Alfredo Aguirre | `5590` | Carga CRG-04 Nuevo Ideal |

Backoffice: perfil de solución **API + PWA** (API con debug `:5320`, PWA sin debug `:5321`).

Detalle de handoff: `docs/agentes/handoff-ui.md`.
