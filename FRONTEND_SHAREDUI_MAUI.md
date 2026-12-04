# Estándar Oficial de Frontend Multiplataforma Engrama (`SharedUI` + Web `.Client` + App Móvil `.Mobile` MAUI)

> **Documento Canónico de Arquitectura Frontend y Delegación Obligatoria (`agente-frontend-maui`)**  
> **Molde de Referencia en Producción:** `D:\Proyectos\SANTIAGOIA\SantiagoConectaIA\` (`SantiagoConecta.SharedUI`, `SantiagoConectaFront`, `SantiagoConecta.Mobile`).

---

## 1. Regla Obligatoria de Delegación para TODOS los Agentes del Ecosistema

**SIN EXCEPCIÓN**, cualquier agente especialista o principal del ecosistema Conecta / Engrama (`agente-geoconecta`, `agente-conectanegocios`, `agente-santiagoia`, `agente-conectacontrol`, `agente-incubadora`, o cualquier agente de departamento nuevo) **DEBE** cumplir esta directriz:

1. **Si Dirección (Alan / Magdaleno) solicita crear desde cero un Frontend público / cliente / portal ciudadano o App Móvil** para un proyecto nuevo o existente:
   - **Acude y delega la construcción del Frontend a `agente-frontend-maui`** (o al agente `-front` asignado al departamento), quien creará la triada `{Proyecto}.SharedUI` + `{Proyecto}.Client` (Blazor WASM) + `{Proyecto}.Mobile` (`.NET MAUI Blazor Hybrid`).
2. **Si Dirección solicita modificaciones, rediseño UX/UI, nuevas pantallas o ajustes en el Frontend público/cliente o App Móvil**:
   - **Es responsabilidad directa de `agente-frontend-maui` (o el agente `-front` del departamento)** ejecutar dichos cambios dentro de `{Proyecto}.SharedUI` para que **con una sola modificación queden actualizadas simultáneamente la versión Web y la App Móvil (Android / iOS / Windows)**.
3. **División Clara entre los 2 Perfiles de Ingeniería**:
   - **Agente Backend + Admin PWA (`PlantillaPWA` base):** Es dueño de SQL Server (`spGet*` / `spSave*`), `{Proyecto}.Share` (contratos), `{Proyecto}.API` (Clean Architecture Engrama) y `{Proyecto}.PWA` (Backoffice Administrativo interno).
   - **Agente Frontend Multiplataforma (`agente-frontend-maui`):** Es dueño de `{Proyecto}.SharedUI`, `{Proyecto}.Client`, `{Proyecto}.Mobile` y la actualización de `docs/agentes/handoff-ui.md` (`estado: ui-lista`).

---

## 2. Arquitectura "Un Solo Cambio = Web + App Móvil Lista" (Espejo `SANTIAGOIA`)

Siguiendo el modelo probado en `SANTIAGOIA`, todo ecosistema completo se organiza en **dos mitades limpias** conectadas únicamente por `{Proyecto}.Share` y HTTP `POST api/{Controller}/Post{Accion}`:

```text
{Proyecto}/
├── {Proyecto}.Share/      # Contratos compartidos: Objects/ y DtoModels/ (referenciado por todos)
├── {Proyecto}.API/        # Backend Clean Architecture Engrama + CORS Web y MAUI WebView
├── {Proyecto}.PWA/        # Portal Administrativo Interno (molde exacto AguasMirador)
│
├── {Proyecto}.SharedUI/   # [NÚCLEO ÚNICO UI] Razor Class Library: 100% de Pages, Layout, Componentes, Servicios HTTP y CSS/JS
├── {Proyecto}.Client/     # [HOST WEB] Blazor WebAssembly PWA ligero (monta SharedUI)
└── {Proyecto}.Mobile/     # [HOST NATIVO] .NET MAUI Blazor Hybrid Android/iOS/Windows (monta el mismo SharedUI)
```

---

## 3. Las 5 Reglas de Oro de Implementación en `SharedUI + Client + Mobile`

### Regla 1 — Cero Páginas Duplicadas: Todo Vive en `{Proyecto}.SharedUI`
- `{Proyecto}.SharedUI` incluye una clase marcadora `public class App { }` en la raíz (idéntico a `SantiagoConecta.SharedUI/App.cs`).
- **Prohibido** crear páginas de negocio `.razor` dentro de `{Proyecto}.Client` o `{Proyecto}.Mobile`.
- Ambos hosts enrutan directamente hacia `SharedUI`:
  - En `{Proyecto}.Client/App.razor`:
    ```razor
    <Router AppAssembly="@typeof({Proyecto}.SharedUI.App).Assembly"
            AdditionalAssemblies="new[] { typeof(Program).Assembly }">
        <Found Context="routeData">
            <RouteView RouteData="@routeData" DefaultLayout="@typeof({Proyecto}.SharedUI.Layout.MainLayout)" />
        </Found>
        <NotFound>
            <LayoutView Layout="@typeof({Proyecto}.SharedUI.Layout.MainLayout)">
                <p role="alert">Contenido no encontrado.</p>
            </LayoutView>
        </NotFound>
    </Router>
    ```
  - En `{Proyecto}.Mobile/Components/Routes.razor`:
    ```razor
    <Router AppAssembly="@typeof({Proyecto}.SharedUI.App).Assembly"
            AdditionalAssemblies="new[] { typeof(MauiProgram).Assembly }">
        <Found Context="routeData">
            <RouteView RouteData="@routeData" DefaultLayout="@typeof({Proyecto}.SharedUI.Layout.MainLayout)" />
        </Found>
        <NotFound>
            <LayoutView Layout="@typeof({Proyecto}.SharedUI.Layout.MainLayout)">
                <p role="alert">Contenido no encontrado.</p>
            </LayoutView>
        </NotFound>
    </Router>
    ```

### Regla 2 — Registro Único de Servicios (`DependencyInjection.cs` en `SharedUI`)
- En lugar de duplicar `builder.Services.AddScoped<...>()` manualmente en `Client/Program.cs` y en `Mobile/MauiProgram.cs`, `{Proyecto}.SharedUI` expone un único método de extensión:
  ```csharp
  public static class SharedUiServiceExtensions
  {
      public static IServiceCollection Add{Proyecto}SharedUI(this IServiceCollection services)
      {
          services.AddMudServices();
          // Registrar aquí todos los servicios Data_* / Main* de SharedUI
          return services;
      }
  }
  ```
- Así, cuando agregues un nuevo módulo en `SharedUI`, **tanto la Web como la App Móvil lo heredan automáticamente sin tocar `MauiProgram.cs` ni `Program.cs`**.

### Regla 3 — Activos Estáticos Centralizados (`_content/{Proyecto}.SharedUI/...`)
- Hojas CSS, fuentes, íconos y scripts JS del portal viven **una sola vez** en `{Proyecto}.SharedUI/wwwroot/`.
- Tanto `{Proyecto}.Client/wwwroot/index.html` como `{Proyecto}.Mobile/wwwroot/index.html` los referencian con `_content/{Proyecto}.SharedUI/css/app.css`.

### Regla 4 — Abstracción de Capacidades Nativas (`IPlatformHostService`)
- Nunca pongas directivas `#if ANDROID || IOS` dentro de componentes `.razor` de `SharedUI`.
- Define interfaces limpias en `SharedUI/Abstractions/IPlatformHostService.cs` (ej. almacenamiento seguro, cámara/galería, GPS nativo, abrir enlaces externos) con una implementación Web en `.Client` y una implementación MAUI Essentials en `.Mobile`.

### Regla 5 — Conectividad Local y Productiva en MAUI + CORS en `.API`
- En `{Proyecto}.Mobile/MauiProgram.cs`:
  - En `#if ANDROID && DEBUG` usa `https://10.0.2.2:{PuertoApi}` (puente del emulador Android hacia `localhost` del host) con `ServerCertificateCustomValidationCallback` habilitado únicamente en `DEBUG`.
  - En Windows/iOS `DEBUG` usa `https://localhost:{PuertoApi}`.
- En `{Proyecto}.API/Program.cs`:
  - La política CORS debe permitir los orígenes de `{Proyecto}.PWA`, `{Proyecto}.Client`, cualquier `localhost`/`127.0.0.1` en `Development`, y los orígenes nativos del `BlazorWebView` de MAUI (`https://0.0.0.0` en Android/Windows y `app://0.0.0.0` en iOS/MacCatalyst).

---

## 4. Contrato de Coordinación Backend <-> Frontend (`handoff-ui.md`)

1. Todos los DTOs y modelos viajan por `{Proyecto}.Share` y las llamadas usan `[HttpPost("Post...")]` devolviendo `Response<T>`.
2. Cada vez que `agente-frontend-maui` crea o modifica pantallas en `SharedUI`, actualiza `docs/agentes/handoff-ui.md` (`estado: ui-lista`) detallando rutas, componentes y contratos requeridos para que el Agente Backend y `agente-qa-e2e` estén 100% sincronizados.
