# PLAN MAESTRO INTEGRAL (`PLAN-MAESTRO-002`) — Reemplazo Total de Handy 10x: Backoffice Operativo PWA + App Móvil `.NET 9 MAUI` Offline-First + IA de Producción, Ruteo Óptimo, Crédito, Comodatos y Analítica YoY (`AguasMirador` / `TAMIA`)

- **Fecha de elaboración:** 2026-12-16 (`America/Mexico_City`)
- **Proyecto:** `D:\Proyectos\AguasMirador`
- **Esquema SQL Activo Auditado:** `TAMIA` (base `Engrama` — con **11,593 pedidos**, **45,918 líneas de detalle**, **12,740 visitas**, **559 rutas**, **437 clientes con GPS al 100%**, **19 productos**, **11 zonas** y **4 usuarios** reales migrados de Aguas Frescas El Mirador)
- **División Departamental Oficial:**
  - **Backend + SQL `TAMIA` + Backoffice `AguasMirador.PWA`:** `agente-aguasmirador` (`D:\Proyectos\.worktrees\agente-aguasmirador`)
  - **App Móvil Repartidores (`AguasMirador.SharedUI` + `.Client` + `.Mobile` `.NET 9 MAUI`):** `agente-frontend-maui` (`D:\Proyectos\.worktrees\agente-frontend-maui`)
  - **Certificación E2E Automatizada (`Playwright`):** `agente-qa-e2e` (`D:\Proyectos\.worktrees\agente-qa-e2e`)
- **Script SQL Delta Propuesto (Pendiente de Revisión Humana — NO ejecutado):**
  - `D:\Proyectos\agentes\scripts-sql-pendientes\AguasMirador\20261216_1225_reemplazo_total_handy_operacion_nativa_tamia.sql`

---

## 1. Propósito y Finalidad Estratégica del Aplicativo

El objetivo de este proyecto es **independizar tecnológicamente a Aguas Frescas El Mirador de la plataforma Handy (`handy.la`)**, reemplazando el **100% de las funciones** tanto de su **Portal Web Administrativo (Backoffice)** como de su **Aplicación Móvil de Ventas/Reparto en Ruta**, y agregando **5 capacidades diferenciales de clase empresarial** diseñadas específicamente para una embotelladora y distribuidora regional de bebidas naturales con cadena de frío en Durango:

1. **Soberanía Operativa y Ahorro Directo:** Eliminar el pago recurrente de licencias por usuario móvil de Handy, conservando todo el historial ya migrado en `TAMIA` sin perder continuidad en reportes ni KPIs.
2. **Control Antifraude y Precisión en Calle:** Gobernar desde el Backoffice las reglas exactas de la App Móvil (geocerca estricta configurable a `< 20 m`, detección de GPS falso / *Mock Location*, rastreo GPS continuo en segundo plano durante la jornada laboral, evidencia fotográfica obligatoria en mermas y motivos tipificados de no venta).
3. **5 Superpoderes que Handy NO resuelve para Aguas El Mirador:**
   - **Optimización Matemática de Rutas (`TSP 2-Opt + OSRM`):** Secuencia óptima `#1..#N` por cercanía real para ahorrar combustible, tiempo y desgaste de decisión del chofer.
   - **Crédito y Cobranza Formal por Cliente:** Límites de crédito, días plazo, pagos mixtos, abonos parciales en ruta, antigüedad de saldos y autorización remota (incluso sin internet en la sierra mediante PIN criptográfico de 6 dígitos).
   - **Planificación Diaria de Producción con IA + Clima + Cámara Fría:** Pronóstico exacto de cuántas botellas de cada sabor y presentación (`1 L`, `500 ml`, `Caja 1/4 L`) producir para el día siguiente para erradicar mermas por caducidad y quiebres de stock tempranos.
   - **Gestión Integral de Activos en Comodato (Refrigeradores y Hieleras):** Censo en campo con código QR, levantamiento de solicitudes/cotizaciones de refrigerador desde la app con foto del espacio a instalar, y bitácora fotográfica periódica del estado y exhibición del refri.
   - **Comparativa Interanual Transversal (`Mes vs. Mes del Año Anterior — YoY`):** Integrada de forma nativa en **todos** los módulos del Backoffice PWA.

---

## 2. Radiografía Real de Handy por Rol (Lo que hace Handy hoy y cómo lo reemplazamos y superamos)

Tras auditar la documentación oficial de Handy (`help.handy.la`) y los **59 endpoints reales sondeados** del tenant de Aguas El Mirador (`docs/agentes/handy-probe-matriz.md`), así opera Handy por rol y así queda cubierto en `AguasMirador`:

### 2.1. Roles y Permisos en Handy vs. Roles RBAC en `AguasMirador`

| Rol en Handy | Qué hace en Handy (Web vs. App Móvil) | Rol Equivalente en `AguasMirador` | Superficie que utiliza |
| :--- | :--- | :--- | :--- |
| **Administrador de compañía** | Acceso total al portal web: alta de usuarios, dispositivos, zonas, productos, listas de precios, configuración de geocerca, metas, clientes, rutas y reportes globales. (En El Mirador: *Jonathan Mora*, quien además ocasionalmente opera ruta). | `ADMIN` *(con permiso opcional `bOperaRutaMovil = 1`)* | `AguasMirador.PWA` (Completo) + `AguasMirador.Mobile` |
| **Supervisor** | Monitoreo de rutas en vivo en mapa, revisión de visitas efectivas vs. sin venta, autorización de pedidos/precios, reasignación de clientes y seguimiento de metas de su zona/CEDIS sin alterar configuración global. | `SUPERVISOR` | `AguasMirador.PWA` (Operación, Mapa en Vivo, Crédito, Rutas, Comodatos) |
| **Responsable de Inventario / Liquidador** | En portal web: administra existencias en almacén, **asigna cargas de producto a los camiones/repartidores**, recibe devoluciones sanas y mermas al final del día y ejecuta el **corte/liquidación de ruta** (efectivo + inventario). | `ALMACEN_LIQUIDADOR` | `AguasMirador.PWA` (Cámara Fría, Despacho de Cargas, Liquidación Ciega, Producción IA) |
| **Vendedor (App Móvil — Preventa / Autoventa)** | En App Móvil: inicia jornada, acepta carga a bordo, sigue ruta del día, hace check-in GPS con el cliente, registra **Autoventa** (entrega inmediata del camión) o **Preventa** (pedido para entrega posterior), cobra, da de alta **Prospectos**, registra **Motivos de No Venta** y llena formularios. | `REPARTIDOR` *(Modo Autoventa + Preventa)* | `AguasMirador.Mobile` (`.NET 9 MAUI` Offline-First) |
| **Repartidor (App Móvil — Entregas)** | En App Móvil: recibe hoja de entregas de pedidos levantados previamente, valida mercancía entregada, registra rechazos parciales/totales o devoluciones (`return` / `ullage`) y recaba firma/evidencia. | `REPARTIDOR` *(Modo Entrega / Mixto)* | `AguasMirador.Mobile` (`.NET 9 MAUI` Offline-First) |

### 2.2. Desglose Completo de Módulos de Handy (Backoffice vs. App Móvil)

1. **Backoffice Web de Handy (a reemplazar 100% en `AguasMirador.PWA`):**
   - **Catálogos Maestros:** Usuarios y roles móviles, Zonas geográficas (11 zonas actuales), Categorías/Giros de cliente, Familias y Productos (19 SKUs), Listas de Precios (`LP003`) y Precios Especiales por cliente, Motivos de No Venta (`ResultadoVisita`), Motivos de Devolución y Merma (`MotivoDevolucion`: `return` vs. `ullage`).
   - **Configuración de Reglas Móviles:** Radio máximo en metros para permitir check-in de visita (ej. `20 m`), bloqueo de captura fuera de geocerca, horario de seguimiento GPS de jornada (`07:00` a `19:00`), permisos de edición de precios/descuentos, obligatoriedad de fotografías y reglas de prospectos.
   - **Almacén y Asignación de Cargas a Unidades:** Control de stock en planta, armado de hoja de carga por repartidor/camión (ej. *asignar 80 Horchatas 1L, 60 Limón-Chía 1L y 40 Jamaicas 500ml a Aram Morquecho*), envío de alerta a la app móvil para que el distribuidor **acepte la carga** antes de iniciar ventas, y recargas a mitad del día.
   - **Monitoreo GPS en Tiempo Real:** Mapa en vivo con la última posición y traza del recorrido de cada repartidor, nivel de batería del teléfono, clientes ya visitados (verde), visitados sin venta (ámbar), pendientes (gris) y alertas fuera de geocerca (rojo).
   - **Liquidación / Corte de Ruta:** Conciliación al cierre de jornada de `Carga Inicial + Recargas - Ventas Entregadas - Devoluciones Sanas - Mermas = Diferencia Física` y `Ventas Contado + Cobranza Efectivo - Efectivo/Transferencias Entregadas = Diferencia Monetaria`.
   - **Metas e Indicadores:** Metas de venta por vendedor/periodicidad (`MetaVenta`) y reportes ejecutivos.

2. **App Móvil de Handy (a reemplazar 100% en `AguasMirador.Mobile`):**
   - **Inicio de Jornada y Aceptación de Carga:** Notificación push de carga asignada -> revisión de conteo físico por sabor/presentación -> botón **"Aceptar Carga e Iniciar Ruta"** (o reportar diferencia con observación/foto antes de salir de planta).
   - **Agenda / Hoja de Ruta del Día:** Lista secuencial y mapa de clientes a visitar hoy, buscador rápido, semáforo de saldo/crédito e indicador de si tiene refrigerador/hielera.
   - **Alta de Prospectos en Campo:** Si el repartidor detecta una tienda nueva en el camino, la registra con nombre, encargado, teléfono, giro, foto de fachada y coordenadas GPS exactas. Nace como **Prospecto (`bProspecto = 1`)** y, en el instante en que se le registra su primera venta, el sistema lo promueve automáticamente a **Cliente Directo (`bProspecto = 0`)**.
   - **Check-in Validado por Geocerca (`< 20 m`):** Al llegar al local, valida distancia GPS contra las coordenadas del cliente. Si está fuera del radio permitido por el Backoffice, impide abrir la visita (salvo flujo auditado de recalibración con foto en vivo).
   - **Ejecución Comercial de la Visita:**
     - *Venta a Bordo (Autoventa):* Selecciona botellas entregadas descontando en vivo del stock del camión.
     - *Devoluciones y Cambios Físicos:* Registra botellas devueltas separando **Devolución Sana (`return`)** de **Merma / Caducado / Roto (`ullage`)** y cambios mano a mano 1 a 1.
     - *Preventa / Entrega:* Levanta pedido para día futuro o certifica entrega de pedido previo.
     - *Cobro / Crédito:* Registra pago en efectivo, transferencia o cargo a crédito del cliente (si tiene línea disponible), o cobra abonos a facturas anteriores.
     - *Visita Sin Venta:* Si no dejó producto, despliega formulario obligatorio de 1 toque con los motivos configurados (`Todavía tiene producto`, `Tienda cerrada`, `Contacto no encontrado`, `Sin dinero`, `Otro` + comentario/foto opcional).
   - **Pre-cierre de Ruta en Móvil:** Resumen de botellas sobrantes en el camión y efectivo a entregar antes de pasar con el liquidador en planta.

---

## 3. Dictamen Técnico sobre `.NET MAUI`: ¿Puede con GPS Siempre Activo, Geocerca `< 20 m`, Push Notifications y Modo Offline?

> **Respuesta Directa y Verificada (`agente-frontend-maui`):** **SÍ, al 100%. No necesitas cambiar de lenguaje ni salirte de C# / .NET 9.**

### 3.1. Por qué `.NET 9 MAUI Blazor Hybrid` SÍ cumple con calidad industrial (y qué trampa debemos evitar)

- **Lo que NO funcionaría:** Usar una PWA web abierta en Google Chrome del celular. Los navegadores móviles matan el GPS apenas se bloquea la pantalla.
- **Cómo funciona `.NET 9 MAUI Blazor Hybrid` (`AguasMirador.SharedUI` + `AguasMirador.Mobile`):** Compila a un **APK/AAB 100% nativo de Android** (y `.ipa` nativo de iOS). Tiene acceso directo en C# a las mismas APIs del sistema operativo que Kotlin o Swift:
  1. **GPS Activo toda la jornada (7:00 AM – 7:00 PM) incluso con pantalla apagada y sin señal:** Se programa un **`Android ForegroundService` nativo** (`[Service(ForegroundServiceType = ForegroundService.TypeLocation)]`) conectado a `FusedLocationProviderClient` de Google Play Services, mostrando una notificación fija (*"Ruta El Mirador activa"*). **Regla de Oro de Arquitectura:** El GPS y la cola de sincronización corren en este servicio C# nativo de fondo, **totalmente separados del `BlazorWebView`**. Así, cuando el repartidor guarda el teléfono bloqueado en la bolsa 4 horas por Guanaceví o Tepehuanes, el GPS sigue guardando puntos cada 20 metros/30 segundos directo en SQLite local sin fallar.
  2. **Geocerca Estricta (`< 20 m`), Anti-Fake GPS y Rebote en Techos de Lámina:**
     - Lee la bandera nativa del kernel `Location.IsMock` / `IsFromMockProvider` para **bloquear aplicaciones de GPS Falso** y alertar al Backoffice.
     - Toma una ráfaga de alta precisión de 3–4 segundos al hacer check-in y compensa el rebote de señal bajo techos metálicos (`DistanciaEfectiva = DistanciaHaversine - min(Accuracy * 0.5, 15m)`).
  3. **Notificaciones Push en Tiempo Real:** Mediante **Firebase Cloud Messaging (`Plugin.Firebase.CloudMessaging` / FCM)** en Android y **APNs** en iOS. Cuando en el PWA asignan una carga al camión o aprueban un crédito, llega notificación con sonido y un *Data Push* despierta al sincronizador de la app automáticamente.
  4. **Operación 100% Offline-First para la Sierra de Durango:** Motor **SQLite local en modo `WAL`** (`sqlite-net-pcl`) + patrón **Transactional Outbox** con `Guid uIdClientGuid` único por operación. El chofer puede vender, dar de alta prospectos, tomar fotos de refrigeradores y cobrar durante 8 horas sin una sola barra de señal; al detectar red 4G o el Wi-Fi de la planta, todo sube en orden sin duplicar jamás un pedido.
  5. **Blindaje contra ahorro agresivo de batería (Xiaomi / Samsung / Motorola):** Al pulsar *"Iniciar Ruta"*, un **Semáforo de Diagnóstico de 3 segundos** verifica GPS encendido, permiso *"Permitir todo el tiempo"* y lanza el diálogo nativo de Android (`ACTION_REQUEST_IGNORE_BATTERY_OPTIMIZATIONS`) para excluir a la app de cierres por batería.
  6. **Ventaja Multiplicadora Engrama:** Siguiendo `FRONTEND_SHAREDUI_MAUI.md` (igual que en `SANTIAGOIA`), todas las pantallas viven en `AguasMirador.SharedUI`, reutilizan los mismos DTOs de `AguasMirador.Share` y mantienen la identidad visual **El Mirador®** (`#F27A1A` / `#121212`).

---

## 4. Diagnóstico Real de nuestra Base de Datos (`TAMIA`) — ¿Qué ya está listo y qué brechas encontramos?

Auditamos en modo **100% solo lectura** todas las tablas, columnas y conteos reales de `TAMIA` en el servidor SQL:

### 4.1. Lo que YA está listo y poblado en `TAMIA` (Activo de alto valor)
- **Historial Comercial Real:** `11,593` pedidos y `45,918` renglones en `TAMIA.Pedido` / `PedidoDetalle` (del `2026-01-19` al `2026-12-14`), más `12,740` visitas en `TAMIA.Visita` (desde `2025-12-23`) y `559` corridas de ruta en `TAMIA.Ruta`.
- **Cartera Georreferenciada al 100%:** `437` clientes en `TAMIA.Cliente` (**los 437 ya tienen `dcLatitud` y `dcLongitud` reales** listos para geocerca de 20m y ruteo óptimo). Además, `TAMIA.Cliente` **ya posee las columnas `bProspecto` (8 prospectos actuales), `mLimiteCredito`, `iDiasCredito` y `mSaldo`**.
- **Catálogo de Sabores y Litros Normalizados:** `19` SKUs activos en `TAMIA.Producto` + `TAMIA.ProductoAtributo` con litros exactos (`1 L = 1.00 L`, `500 ml = 0.50 L`, `Caja 1/4 L = 3.00 L`).
- **Zonas y Motivos Reales:** `11` zonas en `TAMIA.Zona` (*Local, Foránea, Guanaceví, Tepehuanes, Durango, Nuevo Ideal, Santa María, Ciénega, Rodeo, Canatlán, Sierra*), `7` resultados en `TAMIA.ResultadoVisita` y `7` motivos en `TAMIA.MotivoDevolucion` tipificados en `return` y `ullage`.
- **Geocerca en Visita:** `TAMIA.Visita` ya incluye `dcDistanciaClienteM` y `bDentroGeocerca`, y `TAMIA.CfgParametro` ya tiene `RADIO_GEOCERCA_M` (actualmente en `150`, listo para bajarse a `20` o gobernarse por zona).
- **Módulos PWA ya operativos:** *Inteligencia Comercial (Dashboard)*, *Distribuidores y Rutas (lectura + Leaflet)*, *Clientes (Galería + Expediente + Giro + Leaflet)* y *Exportación PDF/Excel/Correo*.

### 4.2. Los 4 Hallazgos Críticos en `TAMIA` que el Plan resuelve desde la Fase 1
1. **Precios en `$0.00` en 13 de los 19 productos:** En `TAMIA.Producto`, sabores clave como *Horchata, Jamaica, Limón-Chía, Pinole, Rompope y Taro* tienen `mPrecio = 0.0000` porque Handy guardaba los precios dentro del JSON crudo de `TAMIA.ListaPrecio` (`LP003`). **Solución en Fase 1:** Crear `TAMIA.ListaPrecioDetalle`, extraer automáticamente los precios de `LP003` y habilitar CRUD de Listas de Precios y Precios Especiales por Cliente.
2. **Crédito histórico fuera de Handy:** Aunque `TAMIA.Cliente` tiene `mLimiteCredito` y `mSaldo`, `TAMIA.Cobranza` tiene **0 filas** y `mSaldo` está en `$0` en los 437 clientes porque en Handy casi todo se registraba como contado (`CASH`). **Solución en Fase 5:** Incluir pantalla de **Carga Rápida de Saldos Iniciales ("Migración de Libreta")** + cuenta corriente formal `TAMIA.CreditoMovimiento`.
3. **Faltan las tablas transaccionales de Operación Propia (Write-Side):** Hoy `TAMIA` es un excelente espejo analítico, pero requiere las tablas operativas limpias para: Credenciales/Roles (`UsuarioAuth`, Push Tokens), Almacén y Lotes Cámara Fría (`InvAlmacenStock`, `InvLoteProduccion`, `InvKardex`), Unidades y Cargas (`CamionUnidad`, `RutaCarga`, `RutaCargaDetalle`), Liquidación Ciega (`RutaLiquidacion`, `RutaLiquidacionDetalle`), Rastreo GPS (`RutaGpsTrack`), Rutas Optimizadas (`RutaPlanSecuencia`), Producción IA (`ProdPlanDiario`, `ProdPlanDetalle`) y Comodatos (`ActivoComodato`, `ActivoAsignacion`, `ActivoSolicitud`, `ActivoBitacoraVisita`).
4. **Idempotencia Offline (`uIdClientGuid`):** Agregar `uIdClientGuid UNIQUEIDENTIFIER` con índice único filtrado en `Pedido`, `Visita` y `Cobranza` para garantizar **cero registros duplicados** cuando la app móvil sincronice desde zonas con internet inestable.

---

## 5. Diseño Funcional y Algorítmico de los 5 Nuevos Superpoderes

### 5.1. Optimización Inteligente de Rutas (`Ahorro de Gasolina y Orden #1..#N`)
- **Cómo funciona:** En `AguasMirador.PWA` -> módulo **Planificador y Optimizador de Rutas**, el administrador o supervisor elige *Zona + Día de la semana + Distribuidor*.
- **Motor Matemático (`Costo $0 de licencias`):**
  1. Filtra los clientes que toca visitar ese día (más prospectos o entregas agendadas) usando sus coordenadas GPS reales en `TAMIA.Cliente`.
  2. Calcula la matriz vial entre puntos con **OSRM** (Open Source Routing Machine con cartografía de Durango, con fallback instantáneo Haversine ajustado por tortuosidad vial en `< 20 ms`).
  3. Ejecuta un algoritmo **TSP Nearest-Neighbor + Refinamiento 2-Opt / Or-Opt** partiendo y regresando a Planta El Mirador, respetando ventanas horarias (ej. escuelas o comedores que cierran temprano).
- **Resultado Visual y Móvil:** Muestra en mapa Leaflet el comparativo *"Ruta habitual vs. Ruta Óptima Sugerida"* con **km ahorrados y tiempo estimado**, permite reordenar manualmente con *drag & drop* si se desea, y al publicar envía la secuencia exacta `#1, #2, #3... #N` a la App Móvil del repartidor con botón directo *"Navegar al siguiente cliente"*.

### 5.2. Módulo Formal de Crédito y Cobranza por Cliente
- **Configuración por Cliente:** En el expediente del cliente en PWA se define: `Crédito Habilitado (Sí/No)`, `Límite de Crédito ($)`, `Días de Plazo (7, 15, 30 días)` y `Política de Bloqueo` (*Bloquear al exceder límite*, *Bloquear si tiene facturas vencidas*, *Solo alerta*).
- **Operación en App Móvil:**
  - El repartidor ve el saldo disponible antes de vender.
  - Soporta **Pago Mixto** en una misma visita (ej. total `$600` -> cliente paga `$250` en efectivo y `$350` quedan a crédito).
  - Permite registrar **Abonos / Cobranza** de notas anteriores (efectivo o transferencia con foto del comprobante), generando recibo digital para enviar por WhatsApp al tendero.
  - **Desbloqueo Remoto sin Internet (PIN HMAC de 6 dígitos):** Si en plena sierra sin señal un cliente confiable rebasa su límite por `$150`, llama por voz al supervisor; el supervisor genera en el PWA un código de 6 dígitos válido solo para ese cliente/fecha/monto, el chofer lo ingresa offline en la app y libera la venta dejando auditoría completa.
- **Tablero de Cartera en PWA:** Antigüedad de saldos (*Al corriente, 1–7 días, 8–15 días, 16–30 días, >30 días*), estado de cuenta descargable en PDF/Excel y conciliación automática dentro de la Liquidación de Ruta.

### 5.3. Módulo de Planificación Diaria de Producción con IA (Anti-Mermas)
- **Finalidad:** Responder cada tarde/mañana con precisión quirúrgica: ***"¿Cuántas botellas exactas de Horchata 1L, Horchata 500ml, Limón-Chía 1L, Jamaica 1L, etc. debemos producir para mañana?"***
- **Fórmula Híbrida Explicable (Histórico + YoY + Clima Open-Meteo + Cámara Fría):**
  $$\text{OrdenProducción}(p, \text{mañana}) = \max\Big(0,\; \big[D_{\text{BaseDíaSemana}}(p) \times F_{\text{ClimaDurango}} \times F_{\text{EstacionalYoY}}\big] + \text{StockSeguridad}(p) + \text{PreventasMañana}(p) - \text{StockSanoCámaraFría}(p)\Big)$$
  - **Factor Clima (`Open-Meteo` automático sin costo):** Consulta temperatura máxima pronosticada y probabilidad de lluvia para mañana en Santiago Papasquiaro y rutas foráneas. Un salto a `> 30°C` incrementa automáticamente la sugerencia en sabores cítricos/frutales (`Limón-Chía`, `Jamaica`, `Tamarindo`, `Piña`, `Té Helado`), mientras que un frente frío o lluvia `> 60%` recorta producción para evitar que se queden botellas.
  - **Protección Asimétrica por Perecibilidad:** Los sabores de **base láctea** (`Horchata`, `Rompope`, `Pinole`, `Taro`) aplican un colchón conservador para **evitar merma por caducidad**, mientras los frutales priorizan evitar quiebres de stock tempranos.
  - **Descuento Real de Cámara Fría:** Resta automáticamente las botellas sanas vigentes que ya están en cámara fría (incluyendo devoluciones sanas inspeccionadas si aplica) y registra cuánto se aprobó y cuánto se produjo realmente para medir la exactitud de la IA (`MAPE`).

### 5.4. Módulo de Activos en Comodato (Refrigeradores y Hieleras)
- **Catálogo e Identificación QR en Backoffice:** Alta de cada refrigerador (1 puerta, 2 puertas) y hielera de la empresa con folio/código QR imprimible (`MIR-REF-001`), marca, modelo, número de serie, costo y **cuota mínima sugerida de compra semanal en litros** para que el equipo sea rentable.
- **3 Flujos en la App Móvil del Repartidor:**
  1. **Censo Rápido de Clientes:** En clientes que aún no han sido censados, aparece una pregunta obligatoria de 5 segundos: *"¿Cuenta con refrigerador o hielera? -> [No tiene] / [Tiene propio] / [Tiene de El Mirador (Escanear QR + Foto)]"*.
  2. **Solicitud / Requisición de Refrigerador o Hielera:** Si un cliente o prospecto solicita un equipo, el repartidor levanta la solicitud desde la app indicando tipo de equipo requerido, volumen estimado de compra, comentarios y **foto obligatoria del espacio físico donde se instalaría** (enchufe/espacio). Esto llega en tiempo real a una **Bandeja de Solicitudes y Cotizaciones** en el Backoffice PWA para que el administrador contacte al cliente, cotice, apruebe o programe entrega.
  3. **Bitácora Fotográfica Completa del Activo:** Cuando un cliente ya tiene refrigerador asignado, la app muestra su ficha y solicita periódicamente (ej. cada 7 días o en cada supervisión) **tomar foto del refrigerador abierto/exhibición**, calificar su estado (*Enfría bien, Limpio, Requiere mantenimiento, Invadido con otro producto*) y alimenta el **Historial Fotográfico Cronológico** en el expediente del cliente en el PWA, además de alertar si un cliente con refrigerador lleva `> 14 días` sin comprar aguas.

### 5.5. Comparativa Transversal Mes vs. Mes del Año Anterior (`YoY`) en todo el PWA
- **Estándar Visual Único (`<ComparativaYoYBar />` y `<YoYChip />`):** Presente en *Inteligencia Comercial*, *Distribuidores y Rutas*, *Clientes*, *Inventario y Producción IA*, *Crédito y Cobranza* y *Activos en Comodato*.
- **Manejo Inteligente de Fechas Históricas:**
  - Como `TAMIA.Pedido` tiene registros detallados desde el **`2026-01-19`**, cualquier comparativa de meses con respaldo a 12 meses atrás calcula automáticamente `Actual vs. Mismo Mes Año Anterior ($ / Litros / Unidades / % Variación)`.
  - Cuando un mes tiene días parciales en el año base (ej. Enero 2026 con 13 días operados), normaliza por **Promedio Diario Operativo** avisando con etiqueta clara para no distorsionar porcentajes.
  - Además, habilitamos una tabla/plantilla simple `TAMIA.ResVentaMensualHistorica` para que Alan pueda subir los cierres mensuales globales de **2025** en Excel (12 renglones) y tener comparativa `2026 vs. 2025` inmediata desde el día 1.

---

## 6. Plan de Trabajo Desglosado por Fases, Alcances y Actividades Paso a Paso

La arquitectura respeta al 100% **Metodología Engrama** y **`PlantillaPWA`**:
`SQL (TAMIA: Tablas + DT* + spGet*/spSave* con bResult/vchMessage)` → `AguasMirador.Share (Objects + DtoModels)` → `AguasMirador.API (Entities sp* + Repository con shema:"TAMIA" + Domain MapperHelper/IResponseHelper + Controller [HttpPost("Post...")])` → `AguasMirador.PWA` (Backoffice) y `AguasMirador.SharedUI + .Client + .Mobile` (App Móvil).

---

### FASE 1 — Cimientos Operativos: Roles/Seguridad, Catálogos Maestros, Precios Reales y Panel de Gobierno Modular
- **Finalidad:** Convertir a `AguasMirador.PWA` en el centro de mando administrativo donde se dan de alta usuarios/repartidores, zonas, productos, precios reales y todas las políticas que gobiernan la app móvil (geocerca de 20m, horarios GPS, motivos).
- **Alcance:** Backoffice PWA + API + SQL `TAMIA` (sin afectar aún a los choferes en calle).
- **Actividades Paso a Paso:**
  1. **SQL (`TAMIA`):** Crear tablas `UsuarioAuth`, `UsuarioDispositivoPush`, `ListaPrecioDetalle`, `ClientePrecioEspecial`, `CamionUnidad` y `CfgReglaOperativa` (con soporte de regla Global, por Zona o por Repartidor).
  2. **Migración de Precios (`LP003`):** Script SQL de extracción automática del JSON de `TAMIA.ListaPrecio` hacia `TAMIA.ListaPrecioDetalle` y actualización de `TAMIA.Producto.mPrecio` para eliminar los 13 productos en `$0.00`.
  3. **Stored Procedures (`TAMIA`):**
     - `spGetUsuariosOperativos`, `spSaveUsuarioOperativo`, `spPostLoginOperativo` (valida credenciales web o PIN móvil y devuelve JWT + perfil + reglas operativas).
     - `spGetCatalogosAdministracion`, `spSaveZonaOperativa`, `spSaveProductoOperativo` (incluyendo costo, vida de anaquel en días y bandera `bBaseLactea`), `spSaveListaPrecioDetalle`, `spSaveClientePrecioEspecial`, `spSaveMotivoOperativo` (No Venta y Devolución/Merma), `spSaveCamionUnidad`.
     - `spGetCfgReglasOperativas`, `spSaveCfgReglaOperativa` (con TVP `DTCfgReglaOperativa`).
  4. **Capas `.Share` y `.API`:** Controladores `AuthOperativoController` (`PostLogin`, `PostRefreshToken`, `PostRegistrarPushToken`), `AdministracionCatalogosController` (`PostGetCatalogos`, `PostSaveUsuario`, `PostSaveZona`, `PostSaveProducto`, `PostSavePrecios`, `PostSaveUnidad`) y `ConfiguracionOperativaController` (`PostGetReglas`, `PostSaveReglas`).
  5. **Pantallas en `AguasMirador.PWA`:**
     - Módulo **Administración y Catálogos** (`/administracion-catalogos`): Tabs para *Distribuidores y Usuarios (roles)*, *Camiones/Unidades*, *Zonas*, *Productos y Listas de Precios* y *Motivos de Visita/Merma*.
     - Módulo **Configuración Operativa Móvil** (`/configuracion-operativa`): Tarjetas interactivas con switches y sliders para configurar **Radio de Geocerca en metros (ej. `20 m` local / `60 m` rural)**, política ante fuera de geocerca (*Bloqueo estricto* vs. *Permitir con foto auditada*), horario de GPS en segundo plano, bloqueo por exceso de crédito y frecuencia de foto de refrigerador.

---

### FASE 2 — Almacén / Cámara Fría, Despacho de Cargas a Unidades y Liquidación Ciega de Ruta
- **Finalidad:** Reemplazar y blindar el ciclo físico diario de botellas: inventario en planta -> asignación de carga al camión -> aceptación en app móvil -> cuadre exacto de botellas, mermas y dinero al regresar.
- **Alcance:** Backoffice PWA + API + SQL `TAMIA` + Notificación Push de Carga.
- **Actividades Paso a Paso:**
  1. **SQL (`TAMIA`):** Crear tablas `InvAlmacenStock` (`CAMARA_FRIA`, `CUARTO_MERMA`, `CUARTO_DEVOLUCION`), `InvLoteProduccion` (control FEFO por caducidad), `InvKardex`, `RutaCarga`, `RutaCargaDetalle` (TVP `DTRutaCargaDetalle`), `RutaLiquidacion` y `RutaLiquidacionDetalle` (TVP `DTRutaLiquidacionDetalle`).
  2. **Stored Procedures (`TAMIA`):**
     - `spGetInventarioAlmacen` (stock actual por sabor/presentación, litros, lotes próximos a caducar y comparativa YoY de rotación).
     - `spSaveMovimientoAlmacen` (entradas de producción, ajustes, bajas por merma en planta).
     - `spSaveAsignarCargaUnidad` (reserva/descuenta stock de Cámara Fría, crea la carga en estatus `NOTIFICADA` ligada al distribuidor y unidad).
     - `spGetCargasPendientesChofer` y `spSaveResponderCargaChofer` (el distribuidor **Acepta** la carga pasando a inventario a bordo de su ruta activa, o **Rechaza/Observa** devolviendo al almacén para corrección).
     - `spGetPreLiquidacionRuta` (calcula automáticamente todo lo cargado, recargado, vendido, cambiado mano a mano, devuelto sano, merma reportada con foto, ventas efectivo, transferencias, crédito y cobranza).
     - `spSaveCerrarLiquidacionRuta` (registra el conteo físico real del liquidador y el efectivo recibido, calcula faltantes/sobrantes, reingresa devoluciones sanas a Cámara Fría/Cuarentena, manda mermas a `CUARTO_MERMA` y cierra formalmente `TAMIA.Ruta`).
  3. **Capas `.Share` y `.API`:** `InventarioCargasController` (`PostGetStock`, `PostSaveEntradaProduccion`, `PostSaveAsignarCarga`, `PostGetCargasRuta`, `PostResponderCarga`, `PostGetPreLiquidacion`, `PostSaveLiquidacion`) + `FirebasePushNotificationService` para disparar alerta push inmediata al celular del distribuidor cuando se le asigna una carga.
  4. **Pantallas en `AguasMirador.PWA`:**
     - Módulo **Almacén, Cargas y Liquidación** (`/almacen-cargas`):
       - *Tab 1: Cámara Fría y Kardex* (tarjetas por sabor `1 L` / `500 ml` / `1/4 L`, semáforo de stock mínimo y entradas rápidas).
       - *Tab 2: Despacho de Cargas a Camiones* (matriz ágil tipo hoja de andén para capturar botellas por sabor, botón *"Cargar sugerencia IA"* y estado en vivo: `Enviada al celular` -> `Aceptada por Aram 07:14 AM`).
       - *Tab 3: Corte y Liquidación de Ruta* (vista comparativa lado a lado *Esperado por Sistema vs. Contado en Andén* + arqueo de efectivo/transferencias/crédito + impresión de comprobante de cierre PDF con firma).

---

### FASE 3 — Fundación de la App Móvil `.NET 9 MAUI` (`SharedUI + Client + Mobile`), GPS Siempre Activo, Geocerca `< 20 m` y Motor Offline-First
- **Finalidad:** Construir el cascarón industrial nativo para Android/iOS (y simulador web QA) que garantiza GPS ininterrumpido en segundo plano, notificaciones Push y almacenamiento local sin internet.
- **Alcance:** Nuevos proyectos `AguasMirador.SharedUI`, `AguasMirador.Client` y `AguasMirador.Mobile` en `AguasMirador.sln` (`agente-frontend-maui`) + endpoints de sincronización y telemetría en `AguasMirador.API`.
- **Actividades Paso a Paso:**
  1. **Scaffolding Multiplataforma (`FRONTEND_SHAREDUI_MAUI.md`):** Crear `AguasMirador.SharedUI` (Razor Class Library con MudBlazor e identidad El Mirador), `AguasMirador.Client` (Host Web WASM para pruebas rápidas y QA Playwright) y `AguasMirador.Mobile` (`.NET 9 MAUI Blazor Hybrid` con `net9.0-android`, `net9.0-ios`, `net9.0-windows`). Configurar CORS en `AguasMirador.API` para `https://0.0.0.0` y `app://0.0.0.0`.
  2. **Servicio Nativo de GPS en Segundo Plano (`RutaGpsForegroundService`):**
     - Implementar en `Platforms/Android/` el servicio `foregroundServiceType="location"` con `FusedLocationProviderClient` (y `CLLocationManager` en iOS).
     - Guardar trazas GPS (`lat, lng, accuracy, velocidad, batería, bEsMockGps, timestamp`) en tabla SQLite `LocalGpsBreadcrumb` cada 25 segundos o 20 metros de avance, enviándolas en lotes comprimidos a `POST api/MovilSync/PostSubirGpsLote` (`TAMIA.spSaveRutaGpsTrackLote` con TVP `DTRutaGpsTrack`).
  3. **Validador Nativo de Geocerca (`< 20 m`) y Anti-Mock GPS:**
     - Implementar `IGpsTrackingService.ValidateCheckInAsync` con detección de apps de GPS falso (`IsMock`), muestreo de ráfaga de 4 segundos y validación contra el radio descargado desde `CfgReglaOperativa`.
  4. **Motor SQLite Offline-First (`WAL` + `Transactional Outbox`):**
     - Descarga del **Paquete Matutino de Ruta** (`POST api/MovilSync/PostDescargarPaqueteRuta`): guarda en el teléfono clientes, coordenadas, precios aplicables, saldos/créditos, inventario del camión aceptado, comodatos QR y catálogos de motivos.
     - Cola saliente `LocalSyncOutbox` con `Guid uIdClientGuid`, reintentos automáticos al recuperar conectividad y barra superior con estado de sincronización en vivo.
  5. **Notificaciones Push (Firebase FCM) y Cámara Comprimida (`SkiaSharp`):**
     - Integrar recepción de Push Notifications para cargas asignadas, cambios de ruta y autorizaciones de crédito.
     - Servicio `IEvidenceCameraService` que toma fotografía directa de cámara (bloqueando galería cuando la regla exige foto en vivo), la comprime a `~140 KB` con estampa de fecha/coordenadas y la sube en cola independiente a `POST api/MovilSync/PostSubirEvidenciaFoto`.
  6. **Monitor GPS en Tiempo Real en `AguasMirador.PWA`:**
     - Agregar en **Distribuidores y Rutas** el tab **"Mapa en Vivo Hoy"** mostrando ubicación actual de cada camión, porcentaje de batería del celular, progreso de visitas (`14/32`) y alertas de geocerca o GPS falso.

---

### FASE 4 — Operación Comercial Completa en la App Móvil: Cargas, Prospectos → Clientes, Visitas, Ventas, Devoluciones/Mermas y Sin Venta
- **Finalidad:** Lograr paridad funcional del 100% con la App Móvil de Handy para que un distribuidor opere toda su jornada de principio a fin desde `AguasMirador.Mobile`.
- **Alcance:** Pantallas operativas en `AguasMirador.SharedUI` + SPs transaccionales idempotentes en `TAMIA`.
- **Actividades Paso a Paso:**
  1. **SQL (`TAMIA`):** Agregar columna `uIdClientGuid` e índices únicos filtrados a `Cliente`, `Visita`, `Pedido` y `Cobranza`. Crear `spSaveProspectoClienteMovil`, `spSaveVisitaOperativa` y `spSavePedidoOperativo` (que dentro de una misma transacción inserta el pedido + `DTPedidoDetalle`, registra mermas/devoluciones, descuenta del stock de ruta y **si el cliente tenía `bProspecto = 1`, lo convierte automáticamente a `bProspecto = 0` guardando `dtConversionClienteUtc`**).
  2. **Flujo 1 en App Móvil — Inicio de Día y Aceptación de Carga:**
     - Pantalla de **Semáforo de Permisos y Batería** -> tarjeta de **Carga Asignada** con desglose de botellas por sabor -> botón **Aceptar Carga** (o reportar diferencia) -> encendido automático del GPS de jornada.
  3. **Flujo 2 en App Móvil — Mi Ruta del Día e Inventario a Bordo:**
     - Vista rápida de paradas ordenadas `#1..#N` + pestaña de mapa offline/online + indicador flotante de **Inventario restante en el camión** (separando *Disponible para venta*, *Devolución sana recolectada* y *Merma recolectada*).
  4. **Flujo 3 en App Móvil — Alta de Prospectos en Calle:**
     - Formulario táctil de 20 segundos: Nombre del negocio, Encargado, Teléfono/WhatsApp, Giro comercial, captura automática de GPS de alta precisión y foto del local. Se guarda localmente con etiqueta **`PROSPECTO`** y permite venderle de inmediato o dejarlo agendado; al venderle por primera vez cambia automáticamente a **`CLIENTE DIRECTO`**.
  5. **Flujo 4 en App Móvil — Check-in y Visita con Cliente (Autoventa, Preventa, Entregas, Devoluciones y No-Venta):**
     - Botón **"Registrar Llegada (Check-in)"** -> valida geocerca `< 20 m`.
     - Captura táctil rápida (`+1`, `+5`, `+10`, teclado numérico) de botellas entregadas por sabor/presentación con cálculo automático de precios según lista del cliente.
     - Sección **"Devoluciones / Cambios / Mermas"**: permite capturar botellas que se le quedaron al cliente eligiendo el motivo (`return` vs `ullage`, pidiendo foto cuando es merma) o hacer cambio físico 1 a 1.
     - Botón alternativo **"No hubo venta"**: abre selector grande de motivos (`Todavía tiene producto`, `Tienda cerrada`, `Sin dinero`, `Contacto no encontrado`, `Otro` + nota rápida) para cerrar la visita en 3 segundos cuando no se surtió.
     - Generación de **Ticket Digital de Visita/Venta** compartible en 1 toque por WhatsApp (y preparado para miniprinter Bluetooth ESC/POS).
  6. **Flujo 5 en App Móvil — Traspaso entre Camiones y Pre-Cierre:**
     - Opción de traspasar botellas entre dos repartidores en calle mediante código QR y pantalla de resumen final rumbo a planta.

---

### FASE 5 — Superpoderes 1 y 2: Optimización Inteligente de Rutas (`2-Opt + OSRM`) y Módulo de Crédito y Cobranza
- **Finalidad:** Automatizar el armado óptimo de rutas para ahorrar gasolina y establecer control financiero formal del crédito otorgado a clientes.
- **Alcance:** Nuevos módulos en `AguasMirador.PWA` + integración directa en `AguasMirador.SharedUI` (App Móvil) + SQL `TAMIA`.
- **Actividades Paso a Paso:**
  1. **Optimización Inteligente de Rutas:**
     - **SQL (`TAMIA`):** Tablas `RutaPlanSecuencia` y `RutaPlanSecuenciaDetalle` (TVP `DTRutaPlanSecuenciaDetalle`), `spGetCandidatosRutaDia`, `spSaveRutaPlanSecuencia` y `spPublicarRutaOptimaADistribuidor`.
     - **Servicio Backend (`RouteOptimizerService.cs` en `.API`):** Algoritmo `Nearest-Neighbor + 2-Opt + Or-Opt` con conector vial OSRM y fallback Haversine, más agrupación geográfica automática para balancear carga entre camiones.
     - **UI en `AguasMirador.PWA`:** Simulador visual sobre mapa Leaflet que compara la ruta desordenada vs. la ruta optimizada (`#1..#N`), muestra **kilómetros y minutos ahorrados**, permite fijar clientes prioritarios y publica la secuencia al celular del distribuidor.
     - **UI en App Móvil:** Muestra el orden sugerido `#1..#N`, distancia al siguiente cliente y botón de navegación GPS giro a giro (Google Maps / Waze externo en 1 toque).
  2. **Crédito y Cobranza Formal:**
     - **SQL (`TAMIA`):** Tabla `CreditoMovimiento`, `spSaveConfigurarCreditoCliente`, `spSaveCargaSaldosInicialesMasiva` (TVP para migrar la libreta actual), `spSaveRegistrarCobranzaRuta`, `spGetCarteraCreditoAntiguedad` y `spGetEstadoCuentaCliente`.
     - **Servicio de Desbloqueo Offline (`OfflineCreditPinService.cs`):** Generador/validador HMAC-SHA256 de PIN de 6 dígitos para autorizar excesos puntuales de crédito incluso cuando el repartidor no tiene señal de internet.
     - **UI en `AguasMirador.PWA`:** Módulo **Crédito y Cobranza** (`/credito-cobranza`) con KPIs de cartera total, vencida, antigüedad de saldos, asistente de saldos iniciales, generador de PIN de autorización extraordinaria y pestaña de crédito dentro del Expediente de Cliente.
     - **UI en App Móvil:** Semáforo de crédito disponible del cliente, pago mixto (`Contado + Crédito`), bloqueo automático si rebasa límite/vencimiento y pantalla de **Cobranza de Saldo Pendiente** con recibo foliado.

---

### FASE 6 — Superpoder 3: Módulo de Planificación Diaria de Producción con IA + Clima + Cámara Fría
- **Finalidad:** Estimar científicamente cuántas botellas de cada sabor y presentación producir para el día siguiente evitando mermas y desabasto.
- **Alcance:** Motor IA/Estadístico en `.API` + SQL `TAMIA` + Módulo de Producción en `AguasMirador.PWA`.
- **Actividades Paso a Paso:**
  1. **SQL (`TAMIA`):** Tablas `ProdPlanDiario` y `ProdPlanDetalle` (TVP `DTProdPlanDetalle`), `spGetInsumosPronosticoProduccion` (extrae curvas por SKU, mismo día de semana, tendencia 14d, YoY/estacionalidad, preventas agendadas, quiebres tempranos y stock sano actual en `InvAlmacenStock`), `spSavePlanProduccionDiario` y `spSaveCerrarProduccionReal`.
  2. **Conector Climático Automático (`OpenMeteoWeatherService.cs`):** Worker ligero en `.API` que descarga y guarda en `TAMIA.OpeClimaPronostico` las temperaturas máximas/mínimas y probabilidad de lluvia de los próximos 7 días en Santiago Papasquiaro y cabeceras de ruta en Durango (sin costo de API Key).
  3. **Motor de Pronóstico (`ProduccionForecastEngine.cs`):** Calcula por cada uno de los 19 SKUs la demanda esperada ajustada por elasticidad de temperatura/lluvia, suma el stock de seguridad diferenciado (conservador en lácteos para cero merma, protector en frutales en días calurosos), resta la existencia sana actual en Cámara Fría y genera explicación legible de por qué sugiere cada cifra + sugerencia de distribución de carga por camión.
  4. **UI en `AguasMirador.PWA` (`/produccion-ia`):**
     - Encabezado con pronóstico climático de mañana y comparativa contra la misma semana/mes del año anterior.
     - Tabla interactiva por sabor y presentación (`1 L`, `500 ml`, `Caja 1/4 L`): *Stock Actual en Cámara Fría* | *Demanda IA Mañana* | *Botellas Sugeridas a Producir* | *Ajuste Manual del Jefe de Planta* | *Explicación IA*.
     - Botón **"Aprobar Orden de Producción (PDF para Planta)"** y botón **"Registrar Producción Terminada -> Ingresar a Cámara Fría"**.

---

### FASE 7 — Superpoder 4: Módulo de Activos en Comodato (Refrigeradores y Hieleras) + Censo, Solicitudes y Bitácora Fotográfica
- **Finalidad:** Tener control patrimonial y comercial total de qué cliente tiene refrigerador o hielera de la empresa, captar prospectos que requieren equipo para cotizarles y auditar con fotos reales su estado en cada visita.
- **Alcance:** SQL `TAMIA` + API + Módulo Comodatos en `AguasMirador.PWA` + Flujos QR/Fotos en `AguasMirador.SharedUI` (App Móvil).
- **Actividades Paso a Paso:**
  1. **SQL (`TAMIA`):** Tablas `ActivoComodato` (inventario de refris/hieleras con QR), `ActivoAsignacion` (contrato/entrega a cliente), `ActivoSolicitud` (requisiciones levantadas en campo con estatus `NUEVA -> EN_COTIZACION -> APROBADA -> INSTALADA / RECHAZADA`), `ActivoBitacoraVisita` (fotos periódicas y estado físico) y columna `vchEstatusCensoFrio` en `ClienteSegmento`.
  2. **Stored Procedures (`TAMIA`):** `spGetActivosComodato`, `spSaveActivoComodato`, `spSaveAsignarRetirarActivo`, `spSaveCensoFrioCliente`, `spSaveSolicitudActivoMovil`, `spGetSolicitudesActivoBackoffice`, `spSaveDictamenSolicitudActivo` y `spSaveBitacoraFotoActivo`.
  3. **UI en App Móvil (`AguasMirador.SharedUI`):**
     - **Banner de Censo en Visita:** Pregunta rápida a cada cliente no censado si cuenta o no con refrigerador/hielera (propio o de El Mirador).
     - **Botón "Solicitar Refrigerador / Hielera":** Disponible tanto en clientes activos como en prospectos; captura tipo de equipo solicitado, compromiso estimado de botellas, notas y **foto obligatoria del lugar exacto donde se instalaría**.
     - **Bitácora del Refrigerador Asignado:** Escaneo de etiqueta QR (o selección directa), **toma de fotografía del refrigerador** y checklist rápido (*Limpio / Exhibición correcta / Falla enfriamiento*).
  4. **UI en `AguasMirador.PWA` (`/activos-comodato` + pestaña en Expediente del Cliente):**
     - *Tab 1: Padrón y Mapa de Refrigeradores/Hieleras* (con generador de hojas PDF de etiquetas QR listas para imprimir y pegar en los refris, más semáforo de **Rentabilidad / Litros vendidos por refri** y alertas de refris en clientes sin compras `> 14 días`).
     - *Tab 2: Bandeja de Solicitudes y Cotizaciones* (muestra las peticiones levantadas por los repartidores con la foto del local, botón directo a WhatsApp del cliente para pedirle datos/enviarle cotización y cambio de estatus hasta la asignación del equipo).
     - *Tab 3: Galería / Bitácora Fotográfica Cronológica* (también visible dentro del Expediente de cada Cliente).

---

### FASE 8 — Superpoder 5: Comparativa Transversal Mes vs. Mes del Año Anterior (`YoY`) en Todos los Módulos + Certificación QA y Transición Cero-Caídas
- **Finalidad:** Homologar la inteligencia comparativa interanual en todo el sistema, certificar todos los flujos con pruebas automatizadas y apagar Handy sin interrumpir ni un solo día de ventas.
- **Alcance:** Todos los módulos de `AguasMirador.PWA` + `Test Proyecto` (`agente-qa-e2e`) + Protocolo de corte de Handy.
- **Actividades Paso a Paso:**
  1. **SQL y Componente Transversal YoY:**
     - Crear tabla `TAMIA.ResVentaMensualHistorica` + `spSaveImportarHistoricoAnual` (permite cargar totales mensuales 2025 por Excel si Alan desea ver YoY 2026 vs 2025 de inmediato) + función/SP transversal `spGetComparativaYoYModulo` que resuelve modo exacto, modo normalizado por días operados y comparativa Mes vs. Mismo Mes del Año Anterior.
     - Incorporar selector **"Comparar contra: Mismo mes año anterior (YoY) | Periodo inmediato anterior"** y tarjetas `<ComparativaYoYCard />` en:
       1. *Inteligencia Comercial (Dashboard)*
       2. *Distribuidores y Rutas*
       3. *Clientes (Galería y Expediente)*
       4. *Almacén, Cargas y Mermas*
       5. *Producción IA*
       6. *Crédito, Cobranza y Comodatos*
     - Incluir la columna de variación YoY en todos los reportes descargables **PDF (`QuestPDF`) y Excel (`ClosedXML`)**.
  2. **Suite Automatizada Playwright E2E (`agente-qa-e2e` en `D:\Proyectos\Test Proyecto`):**
     - Pruebas automatizadas end-to-end cubriendo: Alta de catálogo/regla geocerca 20m -> Asignación de carga en PWA -> Aceptación en cliente móvil (`AguasMirador.Client` con mock GPS) -> Alta de prospecto y conversión automática a cliente en 1ra venta -> Bloqueo fuera de geocerca -> Venta mixta con crédito y PIN offline -> Solicitud y bitácora de refrigerador -> Liquidación ciega al centavo -> Cálculo de Producción IA y renderizado YoY sin falsos ceros.
  3. **Plan de Transición Gradual y Apagado Seguro de Handy (4 Semanas):**
     - **Semana 1 (Sombra en Planta):** Se corrigen precios `LP003`, se levanta inventario inicial de Cámara Fría, saldos iniciales de crédito y etiquetas QR de refrigeradores. Planta ya prueba Producción IA y Cargas en PWA mientras los choferes siguen en Handy.
     - **Semana 2 (Ruta Piloto "Canario" — 1 Repartidor Local):** Un distribuidor local en Santiago Papasquiaro sale a operar 100% con `AguasMirador.Mobile` (`.NET MAUI`). En `HandySyncOrchestrator` se activa el filtro `vchOrigenOperativo = 'NATIVO_MIRADOR'` para ese chofer (evitando duplicar pedidos) mientras los otros 2 repartidores siguen sincronizando desde Handy.
     - **Semana 3 (Validación Ruta Foránea Sin Señal):** Prueba real en ruta de sierra (*Guanaceví / Tepehuanes*) validando GPS offline, ventas sin red y liquidación al regresar.
     - **Semana 4 (Migración Total y Cancelación de Handy):** Los 4 usuarios pasan a operación 100% nativa en `AguasMirador`, se ejecuta el último respaldo histórico de Handy, se apaga `HANDY_AUTO_SYNC = 0` y se da de baja definitiva la suscripción de Handy.

---

## 7. Resumen Ejecutivo de Entregables por Capa Técnica

| Capa Engrama | Proyectos involucrados | Resumen de Construcción |
| :--- | :--- | :--- |
| **1. Base de Datos (`TAMIA`)** | `AguasMirador/database/` + `scripts-sql-pendientes/AguasMirador/` | 19 tablas operativas nuevas (sin romper ninguna de las actuales), 8 tipos `DT*` (TVP), índices únicos `uIdClientGuid` anti-duplicados offline y ~32 Stored Procedures `spGet*` / `spSave*` con `bResult` y `vchMessage`. |
| **2. Contratos (`.Share`)** | `AguasMirador.Share` | Modelos compartidos `Objects/` y `DtoModels/` consumidos simultáneamente por `.API`, `.PWA` (Backoffice) y `.SharedUI` (App Móvil). |
| **3. Backend (`.API`)** | `AguasMirador.API` | 7 controladores nuevos bajo convención estricta `[HttpPost("Post...")]`, motor de ruteo `2-Opt + OSRM`, motor de pronóstico IA + clima `Open-Meteo`, validador PIN crédito HMAC, Push FCM y almacenamiento de evidencias fotográficas. |
| **4. Backoffice Web (`.PWA`)** | `AguasMirador.PWA` | Evolución de los 3 módulos existentes (YoY + Mapa GPS en Vivo + Pestañas Crédito/Comodato en Cliente) + **6 módulos operativos nuevos**: *Administración/Catálogos*, *Configuración Operativa*, *Almacén/Cargas/Liquidación*, *Optimizador de Rutas*, *Crédito y Cobranza*, *Producción IA* y *Activos en Comodato*. |
| **5. App Móvil Nativa (`.SharedUI` + `.Client` + `.Mobile`)** | `AguasMirador.SharedUI`, `AguasMirador.Client`, `AguasMirador.Mobile` | App nativa `.NET 9 MAUI Blazor Hybrid` (Android/iOS) con `RutaGpsForegroundService` siempre activo, geocerca `< 20 m` anti-Fake GPS, SQLite `WAL` Offline-First, Push FCM, cámara comprimida, QR de refrigeradores y tickets WhatsApp/Bluetooth. |
| **6. Calidad E2E** | `D:\Proyectos\Test Proyecto` | Specs Playwright automatizados para Backoffice PWA + Simulador Móvil Offline/Geocerca. |

---

## 8. Metodología de esta segunda fase — solo HTML, flujos con mocks y E2E antes del backend

> **Esta sección prevalece para el trabajo de frontend de la segunda fase.** Las secciones 1 a 7 describen el producto y el plan de trabajo completos. No se reescriben. Los agentes que reciban este documento para construir pantallas deben obedecer únicamente las reglas de esta sección hasta que el humano declare cerrada la afinación de UI.

### 8.1. Punto de partida (no se reescribe)

Ya existe un avance: proyecto inicial de `AguasMirador`, base de datos `TAMIA` y obtención de los datos reales de Handy (pedidos, visitas, rutas, clientes con GPS, productos, zonas y usuarios). Esa base **se conserva**. En esta fase **no** se migra de nuevo, **no** se altera el esquema y **no** se vuelve a extraer Handy.

### 8.2. Qué sí se desarrolla ahora

Esta segunda fase se construye primero como **interfaz HTML** con **datos y flujos solo mock**:

- Pantallas del backoffice (`AguasMirador.PWA`) y, donde el módulo sea móvil, las pantallas visuales de la app.
- Catálogos, cargas, visitas, ventas, crédito, comodatos, producción, ruteo y el resto de módulos del plan se recorren **de punta a punta** con listas, formularios y estados falsos pero realistas (nombres, precios, sabores, zonas y saldos de ejemplo, no lorem).
- Cada clic, validación, vacío, error y confirmación vive en el mock. El usuario debe poder afinar el flujo detalle a detalle sin esperar un API.

### 8.3. Qué queda prohibido (ahorro de tokens)

**No codificar backend** en esta fase. Queda fuera de alcance:

- Stored procedures, tablas, columnas, tipos `DT*` o cualquier cambio en `TAMIA`.
- Controladores, Domain, Repository, DTOs nuevos de persistencia y sincronización real.
- Llamadas HTTP a la API, Firebase, OSRM, clima o PIN criptográfico “de verdad”.
- Reescribir backend en cada iteración de una pantalla. El afinado ocurre solo en HTML y en los mocks.

Si una pantalla “necesita” un dato que aún no existe en servidor, se inventa en el mock. No se abre una tarea de API para resolverlo.

### 8.4. Cómo se cierra cada módulo

Cuando un módulo queda afinado en mock (flujo completo, estados vacíos y de error incluidos):

1. El agente de frontend deja el módulo navegable solo con mocks.
2. El agente generá las **pruebas E2E de ese módulo contra los mocks**.
3. Esas pruebas quedan como **contrato**: describen el comportamiento que el usuario ya aceptó (rutas, botones, validaciones, datos visibles).

No se pasa al siguiente módulo dejando el anterior sin su spec E2E.

### 8.5. Qué pasa cuando termine el frontend

Solo después de cerrar la afinación de los módulos en mock, un agente posterior implementa el backend (SQL `TAMIA`, API Engrama y, en la app, la sincronización real). Ese agente:

- **No rediseña** las pantallas.
- **Ejecuta las E2E ya escritas** y valida que el backend responde igual que el flujo mock.
- Si una prueba falla, **corrige el backend** (o el adaptador que sustituye el mock), no rehace la UI.

Así se evita reescribir backend en cada iteración de afinado.

### 8.6. Reglas para pegar al agente de frontend

- Trabaja solo HTML / pantallas y datos mock.
- No crees ni modifiques SQL, SPs, controladores, Domain ni Repository.
- Cada flujo debe recorrerse completo con mocks realistas de Aguas El Mirador.
- Al cerrar el módulo, deja indicado qué escenarios debe cubrir el E2E.
- No inventes otro stack. Respeta la solución que ya existe; esta fase solo suma UI y mocks.

### 8.7. Reglas para pegar al agente de E2E

- Escribe Playwright **por módulo**, cuando ese módulo ya está cerrado en mock.
- Las pruebas corren contra la UI con mocks, sin exigir API ni base de datos nueva.
- Cubre el camino feliz, el vacío y el error que la pantalla ya muestra.
- El archivo de pruebas es el contrato que el agente de backend deberá dejar en verde cuando sustituya el mock por `TAMIA`.
