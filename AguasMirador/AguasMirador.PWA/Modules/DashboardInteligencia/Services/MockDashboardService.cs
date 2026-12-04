using AguasMirador.PWA.Modules.DashboardInteligencia.Models;
using MudBlazor;

namespace AguasMirador.PWA.Modules.DashboardInteligencia.Services;

/// <summary>
/// API ficticia del dashboard ejecutivo. Simula latencia y responde datos de aguas frescas HORECA.
/// </summary>
public sealed class MockDashboardService
{
    /// <summary>Catálogo mock de rutas para filtros.</summary>
    public IReadOnlyList<OpcionFiltroMock> Rutas { get; } =
    [
        new() { iId = 0, vchNombre = "Todas las rutas" },
        new() { iId = 1, vchNombre = "Ruta Norte" },
        new() { iId = 2, vchNombre = "Ruta Centro" },
        new() { iId = 3, vchNombre = "Ruta Sur" },
        new() { iId = 4, vchNombre = "Ruta Oriente" }
    ];

    /// <summary>Catálogo mock de vendedores para filtros.</summary>
    public IReadOnlyList<OpcionFiltroMock> Vendedores { get; } =
    [
        new() { iId = 0, vchNombre = "Todos los vendedores" },
        new() { iId = 1, vchNombre = "Juan Pérez" },
        new() { iId = 2, vchNombre = "María López" },
        new() { iId = 3, vchNombre = "Carlos Ruiz" },
        new() { iId = 4, vchNombre = "Ana Mendoza" }
    ];

    /// <summary>
    /// Resuelve fechas efectivas y etiqueta visible según el selector rápido.
    /// </summary>
    public FiltroDashboardMock ResolverPeriodo(
        TipoPeriodoDashboard tipo,
        DateTime? personalizadoInicio = null,
        DateTime? personalizadoFin = null)
    {
        var hoy = DateTime.Today;
        var filtro = new FiltroDashboardMock { TipoPeriodo = tipo };

        switch (tipo)
        {
            case TipoPeriodoDashboard.Hoy:
                filtro.dtFechaInicio = hoy;
                filtro.dtFechaFin = hoy;
                filtro.vchEtiquetaPeriodo = $"Hoy ({hoy:dd/MM/yyyy})";
                break;
            case TipoPeriodoDashboard.EstaSemana:
                var inicioSemana = hoy.AddDays(-(int)hoy.DayOfWeek + (int)DayOfWeek.Monday);
                if (hoy.DayOfWeek == DayOfWeek.Sunday)
                {
                    inicioSemana = hoy.AddDays(-6);
                }

                filtro.dtFechaInicio = inicioSemana;
                filtro.dtFechaFin = hoy;
                filtro.vchEtiquetaPeriodo = $"Esta semana ({inicioSemana:dd/MM} – {hoy:dd/MM})";
                break;
            case TipoPeriodoDashboard.EsteMes:
                filtro.dtFechaInicio = new DateTime(hoy.Year, hoy.Month, 1);
                filtro.dtFechaFin = hoy;
                filtro.vchEtiquetaPeriodo = $"Este mes ({filtro.dtFechaInicio:MMMM yyyy})";
                break;
            default:
                filtro.dtFechaInicio = personalizadoInicio?.Date ?? hoy.AddDays(-7);
                filtro.dtFechaFin = personalizadoFin?.Date ?? hoy;
                filtro.vchEtiquetaPeriodo = $"Personalizado ({filtro.dtFechaInicio:dd/MM} – {filtro.dtFechaFin:dd/MM})";
                break;
        }

        return filtro;
    }

    /// <summary>
    /// Obtiene el Tab 1 (Estado General) con datos simulados adaptados al periodo.
    /// </summary>
    public async Task<EstadoGeneralMock> GetEstadoGeneralAsync(FiltroDashboardMock filtro, CancellationToken ct = default)
    {
        await Task.Delay(280, ct);
        var esHoy = filtro.TipoPeriodo == TipoPeriodoDashboard.Hoy
                    || filtro.dtFechaInicio.Date == filtro.dtFechaFin.Date;

        return new EstadoGeneralMock
        {
            bGranularidadPorHora = esHoy,
            Kpis =
            [
                new KpiPulsoMock
                {
                    vchTitulo = "Ventas totales",
                    vchValorPrincipal = esHoy ? "$48,720" : "$286,450",
                    vchSubtitulo = esHoy ? "62 pedidos / tickets" : "341 pedidos / tickets",
                    dcVariacionPct = esHoy ? 8.4m : 5.2m,
                    vchEtiquetaContextual = "vs. periodo anterior",
                    vchIcono = Icons.Material.Filled.Payments,
                    vchColorAccent = "#A50A3A"
                },
                new KpiPulsoMock
                {
                    vchTitulo = "Cobranza realizada",
                    vchValorPrincipal = esHoy ? "$41,180" : "$241,900",
                    vchSubtitulo = esHoy ? "Efectivo 62% · Transf. 38%" : "Recuperación 84.4%",
                    dcVariacionPct = esHoy ? 3.1m : 1.8m,
                    vchEtiquetaContextual = "sobre venta del periodo",
                    vchIcono = Icons.Material.Filled.AccountBalanceWallet,
                    vchColorAccent = "#0F766E"
                },
                new KpiPulsoMock
                {
                    vchTitulo = "Devoluciones / Mermas",
                    vchValorPrincipal = esHoy ? "$2,140" : "$11,860",
                    vchSubtitulo = esHoy ? "4.4% sobre venta" : "4.1% sobre venta",
                    dcVariacionPct = esHoy ? -1.2m : 0.6m,
                    vchEtiquetaContextual = "meta habitual ≤ 3.5%",
                    vchIcono = Icons.Material.Filled.Recycling,
                    vchColorAccent = "#B45309"
                },
                new KpiPulsoMock
                {
                    vchTitulo = "Efectividad de visitas",
                    vchValorPrincipal = esHoy ? "74%" : "71%",
                    vchSubtitulo = esHoy ? "63 de 85 visitas con venta" : "412 de 580 visitas",
                    dcVariacionPct = esHoy ? 2.5m : -0.8m,
                    vchEtiquetaContextual = "check-ins activos en ruta",
                    vchIcono = Icons.Material.Filled.WhereToVote,
                    vchColorAccent = "#1D4ED8"
                },
                new KpiPulsoMock
                {
                    vchTitulo = "Ticket promedio",
                    vchValorPrincipal = esHoy ? "$786" : "$840",
                    vchSubtitulo = "por pedido efectivo",
                    dcVariacionPct = esHoy ? 4.0m : 2.1m,
                    vchEtiquetaContextual = "canal HORECA + abarrotes",
                    vchIcono = Icons.Material.Filled.ReceiptLong,
                    vchColorAccent = "#7C3AED"
                },
                new KpiPulsoMock
                {
                    vchTitulo = "Avance de ruta",
                    vchValorPrincipal = esHoy ? "68%" : "92%",
                    vchSubtitulo = esHoy ? "3 de 4 rutas en jornada" : "rutas cerradas en periodo",
                    dcVariacionPct = esHoy ? 0m : 1.4m,
                    vchEtiquetaContextual = esHoy ? "en curso" : "cierres a tiempo",
                    vchIcono = Icons.Material.Filled.AltRoute,
                    vchColorAccent = "#BE185D"
                }
            ],
            SerieVentasDevoluciones = esHoy ? ConstruirSerieHoraria() : ConstruirSerieDiaria(filtro),
            VentasPorRuta =
            [
                new() { vchEtiqueta = "Ruta Norte", mValorPrincipal = esHoy ? 14200 : 81200, mValorSecundario = esHoy ? 480 : 2900, vchDetalle = "Juan Pérez" },
                new() { vchEtiqueta = "Ruta Centro", mValorPrincipal = esHoy ? 16850 : 96500, mValorSecundario = esHoy ? 310 : 2100, vchDetalle = "María López" },
                new() { vchEtiqueta = "Ruta Sur", mValorPrincipal = esHoy ? 9800 : 54200, mValorSecundario = esHoy ? 920 : 4100, vchDetalle = "Carlos Ruiz · merma alta" },
                new() { vchEtiqueta = "Ruta Oriente", mValorPrincipal = esHoy ? 7870 : 54550, mValorSecundario = esHoy ? 430 : 2760, vchDetalle = "Ana Mendoza" }
            ],
            ResumenIa = new ResumenIaMock
            {
                vchTituloRango = filtro.vchEtiquetaPeriodo,
                dtUltimaGeneracion = DateTime.Now.AddMinutes(-12),
                vchComoEstuvoLaVenta = esHoy
                    ? "La jornada va 8.4% arriba del mismo día de la semana pasada. Ruta Centro jaló el resultado con Horchata y Jamaica en taquerías; el pico fuerte fue entre 11:00 y 14:00."
                    : "El periodo cierra 5.2% arriba del comparable anterior. Dominan Horchata y Jamaica; Rompope acelera en fondas y banquetes de fin de año.",
                vchQueLlamoLaAtencion = "Ruta Sur concentra 8.2% de devolución (umbral 3.5%). Hay 6 pedidos con precio $0.00 o GPS inválido y 4 clientes programados sin check-in al mediodía.",
                vchQueConvieneHacer = "Reducir carga de Limón-Pepino en Ruta Sur un 20%, reforzar Rompope/Horchata en Norte-Centro y auditar los pedidos con precio cero antes del cierre de liquidación."
            },
            Alertas =
            [
                new()
                {
                    vchSeveridad = "Alta",
                    vchCategoria = "Merma",
                    vchDescripcion = "Ruta Sur registra 8.2% de devolución en el rango (por encima del 3.5% habitual).",
                    vchAccion = "Ver ruta"
                },
                new()
                {
                    vchSeveridad = "Media",
                    vchCategoria = "Datos",
                    vchDescripcion = "6 pedidos capturados con precio unitario en $0.00 o sin coordenada GPS válida.",
                    vchAccion = "Auditar"
                },
                new()
                {
                    vchSeveridad = "Media",
                    vchCategoria = "GPS / Visita",
                    vchDescripcion = "3 check-ins fuera de geocerca en Ruta Oriente (radio > 150 m del cliente).",
                    vchAccion = "Mapa"
                },
                new()
                {
                    vchSeveridad = "Info",
                    vchCategoria = "Temporada",
                    vchDescripcion = "Tendencia al alza en Rompope y Ponche; revisar stock y promos vigentes para Posadas.",
                    vchAccion = "Mercado"
                }
            ]
        };
    }

    /// <summary>
    /// Obtiene el Tab 2 (Análisis de Mercado) con estudio simulado cacheado.
    /// </summary>
    public async Task<AnalisisMercadoMock> GetAnalisisMercadoAsync(HorizonteMercado horizonte, bool regenerar, CancellationToken ct = default)
    {
        await Task.Delay(regenerar ? 650 : 220, ct);

        return new AnalisisMercadoMock
        {
            Horizonte = horizonte,
            dtUltimoEstudio = regenerar ? DateTime.Now : DateTime.Today.AddHours(7).AddMinutes(40),
            Oportunidades =
            [
                new()
                {
                    vchTitulo = "Temporada / Festividad",
                    vchEtiqueta = "Posadas y cenas",
                    vchIcono = Icons.Material.Filled.Celebration,
                    vchCuerpo = "Temporada de Posadas, cenas navideñas y eventos de fin de año. Impulsa sabores festivos como Rompope, Ponche Navideño o Canela en garrafón/bidón (10L–20L) para banquetes, taquerías y restaurantes."
                },
                new()
                {
                    vchTitulo = "Materias primas",
                    vchEtiqueta = "Limón / Naranja",
                    vchIcono = Icons.Material.Filled.Agriculture,
                    vchCuerpo = "Abundancia y baja de precio en limón y naranja de temporada: alto margen disponible. Lanza promoción '3x2 en bidón de Limón con Chía' o descuento por volumen para restaurantes las próximas 2 semanas."
                },
                new()
                {
                    vchTitulo = "Clima y consumo",
                    vchEtiqueta = "Frente frío",
                    vchIcono = Icons.Material.Filled.Thermostat,
                    vchCuerpo = "Descenso de temperatura esta semana: suele bajar la rotación de sabores muy ácidos/fríos. Refuerza Horchata, Rompope y Tamarindo y ajusta carga en rutas para evitar devoluciones."
                }
            ],
            Sabores =
            [
                new() { vchSabor = "Horchata", dcLitrosVendidos = 12800, dcPctMerma = 2.1m, vchTendencia = "Subiendo" },
                new() { vchSabor = "Jamaica", dcLitrosVendidos = 11240, dcPctMerma = 3.4m, vchTendencia = "Estable" },
                new() { vchSabor = "Limón", dcLitrosVendidos = 8600, dcPctMerma = 6.8m, vchTendencia = "Bajando" },
                new() { vchSabor = "Tamarindo", dcLitrosVendidos = 7420, dcPctMerma = 3.0m, vchTendencia = "Estable" },
                new() { vchSabor = "Rompope", dcLitrosVendidos = 6180, dcPctMerma = 1.6m, vchTendencia = "Subiendo" },
                new() { vchSabor = "Limón-Pepino", dcLitrosVendidos = 3900, dcPctMerma = 9.0m, vchTendencia = "Bajando" }
            ],
            Diagnosticos =
            [
                new()
                {
                    vchCaso = "Caso A",
                    vchSeveridad = "Alta",
                    vchTitulo = "Alta merma + clima frío",
                    vchRecomendacion = "Limón-Pepino subió su merma al 9% esta semana. Reduce producción/carga 20% y reasigna capacidad a Horchata y Rompope."
                },
                new()
                {
                    vchCaso = "Caso B",
                    vchSeveridad = "Media",
                    vchTitulo = "Upsell en restaurantes activos",
                    vchRecomendacion = "18 restaurantes compran Horchata y Jamaica cada semana, pero aún no prueban Rompope. Oportunidad estimada: +2,400 L esta quincena."
                },
                new()
                {
                    vchCaso = "Caso C",
                    vchSeveridad = "Info",
                    vchTitulo = "Nuevos sabores viables",
                    vchRecomendacion = "Tendencia en bebidas funcionales: Jamaica-Jengibre, Horchata-Coco o Limón-Hierbabuena, producibles con tu misma línea de extracción y envasado."
                }
            ],
            TendenciasPresentacion =
            [
                "Dispensadores en barra (vitroleros / enfriadoras en comodato) aumentan recompra en fondas y taquerías.",
                "Concentrado vs. listo para servir: el restaurantero valora menos merma y dosificación controlada.",
                "Envases retornables de 10L–20L siguen siendo el argumento de costo por litro más fuerte en HORECA."
            ],
            EstrategiasCompetencia =
            [
                "Promo recurrente: 'En la compra de 4 garrafones, el 5.º gratis' en canal restaurantes.",
                "Kits de degustación de sabores nuevos para el dueño del local antes del fin de semana.",
                "Entregas programadas jueves–viernes para cubrir pico de consumo sabatino."
            ],
            PlanAccion =
            [
                new()
                {
                    vchMeta = "+1,800 L Rompope en 15 días",
                    vchProducto = "Rompope 20L",
                    vchSegmento = "Banquetes, fondas y taquerías con evento",
                    vchMensajePromo = "Prueba Rompope Mirador: 1 bidón de degustación al 50% en tu primera pedido de temporada."
                },
                new()
                {
                    vchMeta = "Bajar merma Limón-Pepino a ≤4%",
                    vchProducto = "Limón-Pepino 10L",
                    vchSegmento = "Ruta Sur / clima fresco",
                    vchMensajePromo = "Carga reducida + swap sugerido a Horchata o Tamarindo según stock a bordo."
                },
                new()
                {
                    vchMeta = "Colocar promo 3x2 Limón-Chía",
                    vchProducto = "Limón con Chía 20L",
                    vchSegmento = "Comedores industriales y abarrotes de alto volumen",
                    vchMensajePromo = "3x2 esta quincena por cosecha de limón — aprovecha margen y mueve litros."
                },
                new()
                {
                    vchMeta = "18 upsells de línea temporada",
                    vchProducto = "Mix Horchata + Rompope",
                    vchSegmento = "Restaurantes semanales activos sin Rompope",
                    vchMensajePromo = "Ya confías en nuestra Horchata: suma Rompope para tus Posadas sin cambiar de proveedor."
                }
            ]
        };
    }

    /// <summary>
    /// Obtiene el Tab 3 (Desempeño) con ranking y coaching simulados.
    /// </summary>
    public async Task<DesempenoEquipoMock> GetDesempenoAsync(
        FiltroDashboardMock filtro,
        CriterioRankingDesempeno criterio,
        CancellationToken ct = default)
    {
        await Task.Delay(300, ct);

        var tabla = new List<DesempenoVendedorMock>
        {
            new()
            {
                iIdVendedor = 2, vchVendedor = "María López", vchRuta = "Ruta Centro",
                iClientesVisitados = 30, iClientesAsignados = 32, iPedidos = 28,
                mVenta = 96500, dcPctAvanceMeta = 112, dcEfectividadPct = 87.5m, mTicketPromedio = 3446,
                mMerma = 2100, dcPctMerma = 2.2m, mCobranza = 91000, iMinutosVisitaPromedio = 14,
                dcPctGeocercaOk = 96, vchSemaforo = "Sobresaliente"
            },
            new()
            {
                iIdVendedor = 1, vchVendedor = "Juan Pérez", vchRuta = "Ruta Norte",
                iClientesVisitados = 28, iClientesAsignados = 30, iPedidos = 24,
                mVenta = 81200, dcPctAvanceMeta = 101, dcEfectividadPct = 80.0m, mTicketPromedio = 3383,
                mMerma = 2900, dcPctMerma = 3.6m, mCobranza = 74200, iMinutosVisitaPromedio = 12,
                dcPctGeocercaOk = 91, vchSemaforo = "En ritmo"
            },
            new()
            {
                iIdVendedor = 4, vchVendedor = "Ana Mendoza", vchRuta = "Ruta Oriente",
                iClientesVisitados = 26, iClientesAsignados = 29, iPedidos = 20,
                mVenta = 54550, dcPctAvanceMeta = 88, dcEfectividadPct = 69.0m, mTicketPromedio = 2728,
                mMerma = 2760, dcPctMerma = 5.1m, mCobranza = 48100, iMinutosVisitaPromedio = 9,
                dcPctGeocercaOk = 78, vchSemaforo = "Requiere atención"
            },
            new()
            {
                iIdVendedor = 3, vchVendedor = "Carlos Ruiz", vchRuta = "Ruta Sur",
                iClientesVisitados = 27, iClientesAsignados = 31, iPedidos = 18,
                mVenta = 54200, dcPctAvanceMeta = 79, dcEfectividadPct = 58.1m, mTicketPromedio = 3011,
                mMerma = 4100, dcPctMerma = 7.6m, mCobranza = 39600, iMinutosVisitaPromedio = 8,
                dcPctGeocercaOk = 84, vchSemaforo = "Requiere atención"
            }
        };

        if (filtro.iIdVendedor > 0)
        {
            tabla = tabla.Where(x => x.iIdVendedor == filtro.iIdVendedor).ToList();
        }

        if (filtro.iIdRuta > 0)
        {
            var nombreRuta = Rutas.FirstOrDefault(r => r.iId == filtro.iIdRuta)?.vchNombre;
            if (!string.IsNullOrWhiteSpace(nombreRuta) && nombreRuta != "Todas las rutas")
            {
                tabla = tabla.Where(x => x.vchRuta == nombreRuta).ToList();
            }
        }

        tabla = criterio switch
        {
            CriterioRankingDesempeno.MayorEfectividad => tabla.OrderByDescending(x => x.dcEfectividadPct).ToList(),
            CriterioRankingDesempeno.MenorMerma => tabla.OrderBy(x => x.dcPctMerma).ToList(),
            CriterioRankingDesempeno.MayorCobranza => tabla.OrderByDescending(x => x.mCobranza).ToList(),
            _ => tabla.OrderByDescending(x => x.mVenta).ToList()
        };

        var lider = tabla.FirstOrDefault();
        var focoIndividual = filtro.iIdVendedor > 0 && lider != null;

        return new DesempenoEquipoMock
        {
            KpisEquipo =
            [
                new KpiPulsoMock
                {
                    vchTitulo = focoIndividual ? "Venta del vendedor" : "Líder del periodo",
                    vchValorPrincipal = lider is null ? "—" : $"${lider.mVenta:N0}",
                    vchSubtitulo = lider is null ? "Sin datos" : $"{lider.vchVendedor} · {lider.vchRuta}",
                    dcVariacionPct = lider?.dcPctAvanceMeta - 100m ?? 0,
                    vchEtiquetaContextual = focoIndividual ? "avance vs. meta" : "participación sobre el total",
                    vchIcono = Icons.Material.Filled.EmojiEvents,
                    vchColorAccent = "#A50A3A"
                },
                new KpiPulsoMock
                {
                    vchTitulo = "Efectividad promedio",
                    vchValorPrincipal = tabla.Count == 0 ? "—" : $"{tabla.Average(x => x.dcEfectividadPct):0}%",
                    vchSubtitulo = "visitas con venta / visitas totales",
                    dcVariacionPct = -0.8m,
                    vchEtiquetaContextual = "vs. periodo anterior",
                    vchIcono = Icons.Material.Filled.Insights,
                    vchColorAccent = "#1D4ED8"
                },
                new KpiPulsoMock
                {
                    vchTitulo = "Cumplimiento de visitas",
                    vchValorPrincipal = tabla.Count == 0
                        ? "—"
                        : $"{tabla.Sum(x => x.iClientesVisitados)} / {tabla.Sum(x => x.iClientesAsignados)}",
                    vchSubtitulo = "visitados vs. asignados",
                    dcVariacionPct = 1.5m,
                    vchEtiquetaContextual = "incluye reprogramados",
                    vchIcono = Icons.Material.Filled.Map,
                    vchColorAccent = "#0F766E"
                },
                new KpiPulsoMock
                {
                    vchTitulo = "Alerta merma / cobranza",
                    vchValorPrincipal = tabla.OrderByDescending(x => x.dcPctMerma).FirstOrDefault()?.vchRuta ?? "—",
                    vchSubtitulo = tabla.Count == 0
                        ? "Sin datos"
                        : $"Merma {tabla.Max(x => x.dcPctMerma):0.0}% · menor cobranza relativa",
                    dcVariacionPct = -2.4m,
                    vchEtiquetaContextual = "requiere supervisión",
                    vchIcono = Icons.Material.Filled.WarningAmber,
                    vchColorAccent = "#B45309"
                }
            ],
            VentaVsMermaPorRuta = tabla.Select(x => new BarraComparativaMock
            {
                vchEtiqueta = x.vchRuta,
                mValorPrincipal = x.mVenta,
                mValorSecundario = x.mMerma,
                vchDetalle = x.vchVendedor
            }).ToList(),
            MotivosSinVenta =
            [
                new() { vchEtiqueta = "Local cerrado", mValorPrincipal = 34, mValorSecundario = 0, vchDetalle = "34 visitas" },
                new() { vchEtiqueta = "Tiene inventario", mValorPrincipal = 28, mValorSecundario = 0, vchDetalle = "28 visitas" },
                new() { vchEtiqueta = "Sin presupuesto", mValorPrincipal = 18, mValorSecundario = 0, vchDetalle = "18 visitas" },
                new() { vchEtiqueta = "No estaba el encargado", mValorPrincipal = 12, mValorSecundario = 0, vchDetalle = "12 visitas" },
                new() { vchEtiqueta = "Otro / no especificado", mValorPrincipal = 8, mValorSecundario = 0, vchDetalle = "8 visitas" }
            ],
            TablaDesempeno = tabla,
            CoachingIa = new ResumenIaMock
            {
                vchTituloRango = focoIndividual
                    ? $"Coaching · {lider!.vchVendedor} · {filtro.vchEtiquetaPeriodo}"
                    : $"Diagnóstico de equipo · {filtro.vchEtiquetaPeriodo}",
                dtUltimaGeneracion = DateTime.Now.AddMinutes(-8),
                vchComoEstuvoLaVenta = focoIndividual
                    ? $"{lider!.vchVendedor} muestra ticket promedio de ${lider.mTicketPromedio:N0} y geocerca al {lider.dcPctGeocercaOk:0}%. Sus top clientes concentran Horchata/Jamaica; conviene empujar Rompope en los 6 restaurantes semanales sin línea de temporada."
                    : "María López (Centro) destaca por efectividad 87.5% y baja merma. Buenas prácticas: visita completa en taquerías chicas y colocación activa de promo de volumen.",
                vchQueLlamoLaAtencion = focoIndividual
                    ? "Tiempos de visita cortos y efectividad por debajo del promedio del equipo sugieren prisa en el cierre. Revisar motivos 'tiene inventario' vs. oferta de swap de sabor."
                    : "Carlos Ruiz combina muchas visitas con baja conversión y merma 7.6%. Ana Mendoza tiene 78% de check-ins dentro de geocerca — conviene coaching de ruta y auditoría puntual.",
                vchQueConvieneHacer = focoIndividual
                    ? "Agenda 2 acompañamientos en calle, script de upsell Rompope y meta semanal de efectividad ≥75% con revisión de motivos sin venta al cierre."
                    : "Supervisión a Ruta Sur (merma/cobranza), refuerzo de geocerca en Oriente y compartir el playbook de Centro (ticket y promo) en la junta matutina."
            }
        };
    }

    private static List<PuntoSerieTemporalMock> ConstruirSerieHoraria()
    {
        var horas = new[] { "07:00", "08:00", "09:00", "10:00", "11:00", "12:00", "13:00", "14:00", "15:00", "16:00", "17:00", "18:00", "19:00" };
        var ventas = new[] { 800m, 1600m, 2800m, 3900m, 5200m, 6100m, 5800m, 4900m, 4200m, 3600m, 3100m, 2400m, 1520m };
        var devol = new[] { 40m, 60m, 90m, 120m, 180m, 220m, 250m, 210m, 190m, 160m, 140m, 110m, 70m };
        var prev = new[] { 700m, 1400m, 2500m, 3600m, 4700m, 5600m, 5400m, 4500m, 4000m, 3300m, 2900m, 2200m, 1400m };

        return horas.Select((h, i) => new PuntoSerieTemporalMock
        {
            vchEtiqueta = h,
            mVenta = ventas[i],
            mDevolucion = devol[i],
            mPeriodoAnterior = prev[i],
            iTotalPedidos = (int)(ventas[i] / 780m)
        }).ToList();
    }

    private static List<PuntoSerieTemporalMock> ConstruirSerieDiaria(FiltroDashboardMock filtro)
    {
        var dias = Math.Max(1, (filtro.dtFechaFin.Date - filtro.dtFechaInicio.Date).Days + 1);
        dias = Math.Min(dias, 31);
        var lista = new List<PuntoSerieTemporalMock>();
        var rnd = new Random(42);

        for (var i = 0; i < dias; i++)
        {
            var fecha = filtro.dtFechaInicio.Date.AddDays(i);
            var venta = 18000m + rnd.Next(0, 9000);
            lista.Add(new PuntoSerieTemporalMock
            {
                vchEtiqueta = fecha.ToString("dd/MM"),
                mVenta = venta,
                mDevolucion = Math.Round(venta * (0.03m + (decimal)rnd.NextDouble() * 0.04m), 0),
                mPeriodoAnterior = Math.Round(venta * 0.92m, 0),
                iTotalPedidos = (int)(venta / 820m)
            });
        }

        return lista;
    }
}
