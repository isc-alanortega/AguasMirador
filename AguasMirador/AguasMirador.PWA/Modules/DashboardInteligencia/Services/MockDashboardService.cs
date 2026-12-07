using AguasMirador.PWA.Modules.DashboardInteligencia.Models;
using MudBlazor;

namespace AguasMirador.PWA.Modules.DashboardInteligencia.Services;

/// <summary>
/// API ficticia del dashboard ejecutivo. Simula latencia y responde datos de aguas frescas HORECA.
/// </summary>
public sealed class MockDashboardService
{
    private readonly List<AlertaOperativaMock> _alertasPersistidas = new();
    private readonly List<AccionComercialMock> _accionesPersistidas = new();
    private readonly List<AnalisisIaBitacoraMock> _bitacoraAnalisis = new();
    private bool _estadoInicializado;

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

    /// <summary>Resuelve fechas efectivas y etiqueta visible según el selector rápido.</summary>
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

    /// <summary>Tab 1 — Estado General con KPIs profesionales y frescura de sync.</summary>
    public async Task<EstadoGeneralMock> GetEstadoGeneralAsync(FiltroDashboardMock filtro, CancellationToken ct = default)
    {
        await Task.Delay(280, ct);
        AsegurarEstadoInicial();
        var esHoy = filtro.TipoPeriodo == TipoPeriodoDashboard.Hoy
                    || filtro.dtFechaInicio.Date == filtro.dtFechaFin.Date;

        return new EstadoGeneralMock
        {
            dtUltimaSyncHandy = DateTime.Now.AddMinutes(-6),
            bGranularidadPorHora = esHoy,
            Kpis =
            [
                new KpiPulsoMock
                {
                    vchTitulo = "Venta neta",
                    vchValorPrincipal = esHoy ? "$46,180" : "$271,290",
                    vchSubtitulo = esHoy ? "Bruta $48,720 · 62 pedidos" : "Bruta $286,450 · 341 pedidos",
                    dcVariacionPct = esHoy ? 7.8m : 4.9m,
                    vchEtiquetaContextual = "vs. periodo comparable",
                    vchIcono = Icons.Material.Rounded.Payments,
                    vchColorAccent = "#F27A1A"
                },
                new KpiPulsoMock
                {
                    vchTitulo = "Litros vendidos",
                    vchValorPrincipal = esHoy ? "9,640 L" : "56,820 L",
                    vchSubtitulo = "garrafón / bidón / presentación",
                    dcVariacionPct = esHoy ? 6.2m : 3.8m,
                    vchEtiquetaContextual = "volumen operativo",
                    vchIcono = Icons.Material.Rounded.WaterDrop,
                    vchColorAccent = "#0284C7"
                },
                new KpiPulsoMock
                {
                    vchTitulo = "Cobranza",
                    vchValorPrincipal = esHoy ? "$41,180" : "$241,900",
                    vchSubtitulo = esHoy ? "Recup. 89% · Cartera vencida $6,420" : "Recup. 89% · Cartera $38,200",
                    dcVariacionPct = esHoy ? 3.1m : 1.8m,
                    vchEtiquetaContextual = "efectivo 62% · transf. 38%",
                    vchIcono = Icons.Material.Rounded.AccountBalanceWallet,
                    vchColorAccent = "#5E9E28"
                },
                new KpiPulsoMock
                {
                    vchTitulo = "Devolución",
                    vchValorPrincipal = esHoy ? "$1,420 (2.9%)" : "$7,460 (2.6%)",
                    vchSubtitulo = "motivo tipo return",
                    dcVariacionPct = esHoy ? -0.4m : 0.2m,
                    vchEtiquetaContextual = "separado de merma",
                    vchIcono = Icons.Material.Rounded.Undo,
                    vchColorAccent = "#D97706"
                },
                new KpiPulsoMock
                {
                    vchTitulo = "Merma",
                    vchValorPrincipal = esHoy ? "$1,120 (2.3%)" : "$7,700 (2.7%)",
                    vchSubtitulo = "motivo tipo ullage · meta ≤ 3.5%",
                    dcVariacionPct = esHoy ? 0.8m : 1.1m,
                    vchEtiquetaContextual = "salud operativa",
                    vchIcono = Icons.Material.Rounded.Recycling,
                    vchColorAccent = "#C23B4A"
                },
                new KpiPulsoMock
                {
                    vchTitulo = "Efectividad visitas",
                    vchValorPrincipal = esHoy ? "74%" : "71%",
                    vchSubtitulo = esHoy ? "63 de 85 con venta" : "412 de 580 con venta",
                    dcVariacionPct = esHoy ? 2.5m : -0.8m,
                    vchEtiquetaContextual = "resultado efectivo Handy",
                    vchIcono = Icons.Material.Rounded.WhereToVote,
                    vchColorAccent = "#0F766E"
                },
                new KpiPulsoMock
                {
                    vchTitulo = "Ticket promedio",
                    vchValorPrincipal = esHoy ? "$786" : "$840",
                    vchSubtitulo = "venta neta / pedidos efectivos",
                    dcVariacionPct = esHoy ? 4.0m : 2.1m,
                    vchEtiquetaContextual = "HORECA + abarrotes",
                    vchIcono = Icons.Material.Rounded.ReceiptLong,
                    vchColorAccent = "#B47B00"
                },
                new KpiPulsoMock
                {
                    vchTitulo = "Nivel de servicio",
                    vchValorPrincipal = esHoy ? "94%" : "96%",
                    vchSubtitulo = "entregado / levantado (fill rate)",
                    dcVariacionPct = esHoy ? -1.0m : 0.4m,
                    vchEtiquetaContextual = "preventa",
                    vchIcono = Icons.Material.Rounded.LocalShipping,
                    vchColorAccent = "#0284C7"
                },
                new KpiPulsoMock
                {
                    vchTitulo = "Avance vs. meta",
                    vchValorPrincipal = esHoy ? "102%" : "97%",
                    vchSubtitulo = esHoy ? "meta día $45,200" : "meta periodo $280,000",
                    dcVariacionPct = esHoy ? 2.0m : -3.0m,
                    vchEtiquetaContextual = "prorrateo días hábiles",
                    vchIcono = Icons.Material.Rounded.Flag,
                    vchColorAccent = "#F27A1A"
                }
            ],
            SerieVentasDevoluciones = esHoy ? ConstruirSerieHoraria() : ConstruirSerieDiaria(filtro),
            VentasPorRuta =
            [
                new() { vchEtiqueta = "Ruta Norte", mValorPrincipal = esHoy ? 14200 : 81200, mValorSecundario = esHoy ? 480 : 2900, vchDetalle = "Juan Pérez · merma $280" },
                new() { vchEtiqueta = "Ruta Centro", mValorPrincipal = esHoy ? 16850 : 96500, mValorSecundario = esHoy ? 310 : 2100, vchDetalle = "María López · merma $190" },
                new() { vchEtiqueta = "Ruta Sur", mValorPrincipal = esHoy ? 9800 : 54200, mValorSecundario = esHoy ? 920 : 4100, vchDetalle = "Carlos Ruiz · merma alta" },
                new() { vchEtiqueta = "Ruta Oriente", mValorPrincipal = esHoy ? 7870 : 54550, mValorSecundario = esHoy ? 430 : 2760, vchDetalle = "Ana Mendoza · merma $320" }
            ],
            ResumenIa = new ResumenIaMock
            {
                vchTituloRango = filtro.vchEtiquetaPeriodo,
                dtUltimaGeneracion = DateTime.Now.AddMinutes(-12),
                vchComoEstuvoLaVenta = esHoy
                    ? "Venta neta 7.8% arriba del mismo día de la semana pasada. Centro jaló con Horchata/Jamaica; pico 11:00–14:00. Fill rate 94%."
                    : "Periodo 4.9% arriba del comparable. Dominan Horchata y Jamaica; Rompope acelera en fondas y banquetes de Posadas.",
                vchQueLlamoLaAtencion = "Merma Ruta Sur 7.6% (ullage) vs meta 3.5%. Devolución controlada al 2.9%. 6 pedidos con precio $0 o GPS inválido. Cartera vencida $6,420.",
                vchQueConvieneHacer = "Bajar carga Limón-Pepino 20% en Sur, reforzar Rompope/Horchata Norte-Centro, auditar precios $0 antes del cierre y priorizar cobranza de 4 clientes con saldo > 15 días."
            },
            Alertas = _alertasPersistidas.ToList()
        };
    }

    /// <summary>Marca una alerta como atendida (estado mock en memoria).</summary>
    public Task AtenderAlertaAsync(int iIdAlerta)
    {
        AsegurarEstadoInicial();
        var alerta = _alertasPersistidas.FirstOrDefault(a => a.iIdAlerta == iIdAlerta);
        if (alerta != null)
        {
            alerta.Estado = EstadoAlertaMock.Atendida;
            alerta.vchAccion = "Atendida";
        }

        return Task.CompletedTask;
    }

    /// <summary>Tab 2 — Análisis de Mercado con pronóstico, insumos e historial.</summary>
    public async Task<AnalisisMercadoMock> GetAnalisisMercadoAsync(HorizonteMercado horizonte, bool regenerar, CancellationToken ct = default)
    {
        await Task.Delay(regenerar ? 650 : 220, ct);
        AsegurarEstadoInicial();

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
                    vchIcono = Icons.Material.Rounded.Celebration,
                    vchCuerpo = "Temporada de Posadas y eventos de fin de año. Impulsa Rompope, Ponche Navideño o Canela en garrafón/bidón (10L–20L) para banquetes, taquerías y restaurantes."
                },
                new()
                {
                    vchTitulo = "Materias primas",
                    vchEtiqueta = "Limón / Naranja",
                    vchIcono = Icons.Material.Rounded.Agriculture,
                    vchCuerpo = "Baja de precio en limón y naranja: alto margen. Promo '3x2 bidón Limón con Chía' o descuento por volumen las próximas 2 semanas."
                },
                new()
                {
                    vchTitulo = "Clima y consumo",
                    vchEtiqueta = "Frente frío",
                    vchIcono = Icons.Material.Rounded.Thermostat,
                    vchCuerpo = "Descenso de temperatura: baja rotación de ácidos/fríos. Refuerza Horchata, Rompope y Tamarindo; ajusta carga para evitar merma (ullage)."
                }
            ],
            Sabores =
            [
                new() { vchSabor = "Horchata", dcLitrosVendidos = 12800, dcPctMerma = 2.1m, dcPctDevolucion = 1.2m, vchTendencia = "Subiendo" },
                new() { vchSabor = "Jamaica", dcLitrosVendidos = 11240, dcPctMerma = 3.4m, dcPctDevolucion = 1.8m, vchTendencia = "Estable" },
                new() { vchSabor = "Limón", dcLitrosVendidos = 8600, dcPctMerma = 6.8m, dcPctDevolucion = 2.4m, vchTendencia = "Bajando" },
                new() { vchSabor = "Tamarindo", dcLitrosVendidos = 7420, dcPctMerma = 3.0m, dcPctDevolucion = 1.5m, vchTendencia = "Estable" },
                new() { vchSabor = "Rompope", dcLitrosVendidos = 6180, dcPctMerma = 1.6m, dcPctDevolucion = 0.8m, vchTendencia = "Subiendo" },
                new() { vchSabor = "Limón-Pepino", dcLitrosVendidos = 3900, dcPctMerma = 9.0m, dcPctDevolucion = 3.1m, vchTendencia = "Bajando" }
            ],
            Diagnosticos =
            [
                new()
                {
                    vchCaso = "Caso A",
                    vchSeveridad = "Alta",
                    vchTitulo = "Alta merma + clima frío",
                    vchRecomendacion = "Limón-Pepino: merma 9% (ullage). Reduce producción/carga 20% y reasigna a Horchata y Rompope."
                },
                new()
                {
                    vchCaso = "Caso B",
                    vchSeveridad = "Media",
                    vchTitulo = "Upsell en restaurantes activos",
                    vchRecomendacion = "18 restaurantes compran Horchata/Jamaica semanalmente sin Rompope. Oportunidad ~+2,400 L esta quincena."
                },
                new()
                {
                    vchCaso = "Caso C",
                    vchSeveridad = "Info",
                    vchTitulo = "Nuevos sabores viables",
                    vchRecomendacion = "Tendencia funcional: Jamaica-Jengibre, Horchata-Coco o Limón-Hierbabuena con tu misma línea de extracción."
                }
            ],
            TendenciasPresentacion =
            [
                "Dispensadores en barra (vitroleros / enfriadoras en comodato) aumentan recompra en fondas y taquerías.",
                "Concentrado vs. listo para servir: el restaurantero valora menos merma y dosificación controlada.",
                "Envases retornables 10L–20L siguen siendo el argumento de costo por litro más fuerte en HORECA."
            ],
            EstrategiasCompetencia =
            [
                "Promo: 'En la compra de 4 garrafones, el 5.º gratis' en canal restaurantes.",
                "Kits de degustación de sabores nuevos antes del fin de semana.",
                "Entregas programadas jueves–viernes para cubrir pico sabatino."
            ],
            PlanAccion = _accionesPersistidas.ToList(),
            Pronostico7Dias =
            [
                new() { vchSabor = "Horchata", dcLitrosPronosticados = 3100, dcLitrosSugeridosProduccion = 3200, vchMotivo = "Clima fresco + alta rotación HORECA" },
                new() { vchSabor = "Rompope", dcLitrosPronosticados = 2200, dcLitrosSugeridosProduccion = 2400, vchMotivo = "Posadas / cenas — subir carga" },
                new() { vchSabor = "Jamaica", dcLitrosPronosticados = 2600, dcLitrosSugeridosProduccion = 2550, vchMotivo = "Demanda estable" },
                new() { vchSabor = "Limón-Pepino", dcLitrosPronosticados = 700, dcLitrosSugeridosProduccion = 560, vchMotivo = "Frente frío — bajar 20% para cortar merma" },
                new() { vchSabor = "Tamarindo", dcLitrosPronosticados = 1800, dcLitrosSugeridosProduccion = 1850, vchMotivo = "Sabor especiado favorece temporada" }
            ],
            PreciosInsumo = ConstruirPreciosInsumo(),
            HistorialEstudios =
            [
                new()
                {
                    dtGenerado = DateTime.Today.AddHours(7).AddMinutes(40),
                    vchHorizonte = "Últimos 30 días",
                    vchResumen = "Posadas + limón barato + frente frío → empujar Rompope, bajar Limón-Pepino.",
                    Fuentes = ["SIAP / precios limón", "Open-Meteo pronóstico regional", "Tendencias HORECA bebidas"]
                },
                new()
                {
                    dtGenerado = DateTime.Today.AddDays(-7).AddHours(8),
                    vchHorizonte = "Últimos 30 días",
                    vchResumen = "Jamaica estable; oportunidad upsell Rompope en 14 taquerías semanales.",
                    Fuentes = ["Mercado local abarrotes", "Open-Meteo"]
                },
                new()
                {
                    dtGenerado = DateTime.Today.AddDays(-14).AddHours(8),
                    vchHorizonte = "Últimos 90 días",
                    vchResumen = "Merma Limón-Pepino ya marcada; primer ajuste de carga sugerido.",
                    Fuentes = ["Histórico mermas internas"]
                }
            ]
        };
    }

    /// <summary>Aprueba o descarta una acción del plan comercial (mock en memoria).</summary>
    public Task CambiarEstadoAccionAsync(int iIdRecomendacion, EstadoRecomendacionMock estado)
    {
        AsegurarEstadoInicial();
        var accion = _accionesPersistidas.FirstOrDefault(a => a.iIdRecomendacion == iIdRecomendacion);
        if (accion != null)
        {
            accion.Estado = estado;
        }

        return Task.CompletedTask;
    }

    /// <summary>Tab 3 — Desempeño con meta, km y clientes del vendedor.</summary>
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
                mVenta = 96500, mMeta = 86000, dcPctAvanceMeta = 112, dcEfectividadPct = 87.5m, mTicketPromedio = 3446,
                mMerma = 2100, dcPctMerma = 2.2m, mDevolucion = 1200, mCobranza = 91000, iMinutosVisitaPromedio = 14,
                dcPctGeocercaOk = 96, dcKmRecorridos = 68, vchSemaforo = "Sobresaliente"
            },
            new()
            {
                iIdVendedor = 1, vchVendedor = "Juan Pérez", vchRuta = "Ruta Norte",
                iClientesVisitados = 28, iClientesAsignados = 30, iPedidos = 24,
                mVenta = 81200, mMeta = 80000, dcPctAvanceMeta = 101, dcEfectividadPct = 80.0m, mTicketPromedio = 3383,
                mMerma = 2900, dcPctMerma = 3.6m, mDevolucion = 1800, mCobranza = 74200, iMinutosVisitaPromedio = 12,
                dcPctGeocercaOk = 91, dcKmRecorridos = 74, vchSemaforo = "En ritmo"
            },
            new()
            {
                iIdVendedor = 4, vchVendedor = "Ana Mendoza", vchRuta = "Ruta Oriente",
                iClientesVisitados = 26, iClientesAsignados = 29, iPedidos = 20,
                mVenta = 54550, mMeta = 62000, dcPctAvanceMeta = 88, dcEfectividadPct = 69.0m, mTicketPromedio = 2728,
                mMerma = 2760, dcPctMerma = 5.1m, mDevolucion = 1500, mCobranza = 48100, iMinutosVisitaPromedio = 9,
                dcPctGeocercaOk = 78, dcKmRecorridos = 81, vchSemaforo = "Requiere atención"
            },
            new()
            {
                iIdVendedor = 3, vchVendedor = "Carlos Ruiz", vchRuta = "Ruta Sur",
                iClientesVisitados = 27, iClientesAsignados = 31, iPedidos = 18,
                mVenta = 54200, mMeta = 68000, dcPctAvanceMeta = 79, dcEfectividadPct = 58.1m, mTicketPromedio = 3011,
                mMerma = 4100, dcPctMerma = 7.6m, mDevolucion = 2100, mCobranza = 39600, iMinutosVisitaPromedio = 8,
                dcPctGeocercaOk = 84, dcKmRecorridos = 92, vchSemaforo = "Requiere atención"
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
                    vchSubtitulo = lider is null ? "Sin datos" : $"{lider.vchVendedor} · meta {lider.dcPctAvanceMeta:0}%",
                    dcVariacionPct = lider?.dcPctAvanceMeta - 100m ?? 0,
                    vchEtiquetaContextual = "vs. meta prorrateada",
                    vchIcono = Icons.Material.Rounded.EmojiEvents,
                    vchColorAccent = "#F27A1A"
                },
                new KpiPulsoMock
                {
                    vchTitulo = "Efectividad promedio",
                    vchValorPrincipal = tabla.Count == 0 ? "—" : $"{tabla.Average(x => x.dcEfectividadPct):0}%",
                    vchSubtitulo = "visitas efectivas / totales",
                    dcVariacionPct = -0.8m,
                    vchEtiquetaContextual = "vs. periodo anterior",
                    vchIcono = Icons.Material.Rounded.Insights,
                    vchColorAccent = "#0284C7"
                },
                new KpiPulsoMock
                {
                    vchTitulo = "Cumplimiento visitas",
                    vchValorPrincipal = tabla.Count == 0
                        ? "—"
                        : $"{tabla.Sum(x => x.iClientesVisitados)} / {tabla.Sum(x => x.iClientesAsignados)}",
                    vchSubtitulo = "visitados vs. programados",
                    dcVariacionPct = 1.5m,
                    vchEtiquetaContextual = "calendarEvent Handy",
                    vchIcono = Icons.Material.Rounded.Map,
                    vchColorAccent = "#5E9E28"
                },
                new KpiPulsoMock
                {
                    vchTitulo = "Km / merma alerta",
                    vchValorPrincipal = tabla.Count == 0 ? "—" : $"{tabla.Sum(x => x.dcKmRecorridos):0} km",
                    vchSubtitulo = tabla.Count == 0
                        ? "Sin datos"
                        : $"Merma máx {tabla.Max(x => x.dcPctMerma):0.0}% · {tabla.OrderByDescending(x => x.dcPctMerma).First().vchRuta}",
                    dcVariacionPct = -2.4m,
                    vchEtiquetaContextual = "distanceTravelled + ullage",
                    vchIcono = Icons.Material.Rounded.WarningAmber,
                    vchColorAccent = "#C23B4A"
                }
            ],
            VentaVsMermaPorRuta = tabla.Select(x => new BarraComparativaMock
            {
                vchEtiqueta = x.vchRuta,
                mValorPrincipal = x.mVenta,
                mValorSecundario = x.mMerma,
                vchDetalle = $"{x.vchVendedor} · meta {x.dcPctAvanceMeta:0}%"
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
                    ? $"{lider!.vchVendedor}: ticket ${lider.mTicketPromedio:N0}, geocerca {lider.dcPctGeocercaOk:0}%, {lider.dcKmRecorridos:0} km. Meta {lider.dcPctAvanceMeta:0}%."
                    : "María López (Centro) destaca: efectividad 87.5%, merma baja y meta 112%. Buenas prácticas en taquerías chicas.",
                vchQueLlamoLaAtencion = focoIndividual
                    ? "Tiempos de visita cortos y clientes que dejaron de pedir. Revisar motivos 'tiene inventario' vs. oferta de swap de sabor."
                    : "Carlos Ruiz: muchas visitas, baja conversión y merma 7.6%. Ana Mendoza: geocerca 78%.",
                vchQueConvieneHacer = focoIndividual
                    ? "2 acompañamientos en calle, script upsell Rompope y meta semanal de efectividad ≥75%."
                    : "Supervisión Ruta Sur (merma/cobranza), geocerca Oriente y compartir playbook de Centro en junta matutina."
            },
            ClientesTop = focoIndividual
                ?
                [
                    new() { vchCliente = "Taquería El Pastor", vchSegmento = "Taquería", mVenta = 12400, iDiasSinCompra = 2, vchEstado = "Activo" },
                    new() { vchCliente = "Fonda Doña Licha", vchSegmento = "Fonda", mVenta = 9800, iDiasSinCompra = 1, vchEstado = "Activo" },
                    new() { vchCliente = "Comedor Industrial Sur", vchSegmento = "Comedor", mVenta = 8700, iDiasSinCompra = 3, vchEstado = "Activo" }
                ]
                : new List<ClienteVendedorMock>(),
            ClientesDejaronDeComprar = focoIndividual
                ?
                [
                    new() { vchCliente = "Abarrotes San José", vchSegmento = "Abarrotes", mVenta = 3200, iDiasSinCompra = 28, vchEstado = "EnRiesgo" },
                    new() { vchCliente = "Rest. La Estación", vchSegmento = "Restaurante", mVenta = 4100, iDiasSinCompra = 35, vchEstado = "EnRiesgo" },
                    new() { vchCliente = "Taquería Las Brasas", vchSegmento = "Taquería", mVenta = 2900, iDiasSinCompra = 42, vchEstado = "Perdido" }
                ]
                : new List<ClienteVendedorMock>()
        };
    }

    /// <summary>Tab 4 — Clientes y Crecimiento.</summary>
    public async Task<ClientesCrecimientoMock> GetClientesCrecimientoAsync(FiltroDashboardMock filtro, CancellationToken ct = default)
    {
        await Task.Delay(260, ct);

        return new ClientesCrecimientoMock
        {
            Kpis =
            [
                new KpiPulsoMock
                {
                    vchTitulo = "Activos",
                    vchValorPrincipal = "186",
                    vchSubtitulo = "con compra en el periodo",
                    dcVariacionPct = 4.2m,
                    vchEtiquetaContextual = "base HORECA + detalle",
                    vchIcono = Icons.Material.Rounded.Store,
                    vchColorAccent = "#5E9E28"
                },
                new KpiPulsoMock
                {
                    vchTitulo = "Nuevos",
                    vchValorPrincipal = "12",
                    vchSubtitulo = "alta en el periodo",
                    dcVariacionPct = 20m,
                    vchEtiquetaContextual = "prospectos convertidos",
                    vchIcono = Icons.Material.Rounded.PersonAdd,
                    vchColorAccent = "#0284C7"
                },
                new KpiPulsoMock
                {
                    vchTitulo = "En riesgo",
                    vchValorPrincipal = "17",
                    vchSubtitulo = ">1.5× su frecuencia sin compra",
                    dcVariacionPct = -5m,
                    vchEtiquetaContextual = "asignar a ruta",
                    vchIcono = Icons.Material.Rounded.WarningAmber,
                    vchColorAccent = "#D97706"
                },
                new KpiPulsoMock
                {
                    vchTitulo = "Perdidos / recuperados",
                    vchValorPrincipal = "9 / 4",
                    vchSubtitulo = ">60 días sin compra / reactivados",
                    dcVariacionPct = 2m,
                    vchEtiquetaContextual = filtro.vchEtiquetaPeriodo,
                    vchIcono = Icons.Material.Rounded.SyncAlt,
                    vchColorAccent = "#F27A1A"
                }
            ],
            ParetoTop20 =
            [
                new() { vchCliente = "Comedor Industrial Norte", vchSegmento = "Comedor", vchZona = "Norte", vchVendedor = "Juan Pérez", mVentaPeriodo = 28400, dcPctParticipacion = 9.9m, iDiasSinCompra = 1, vchEstado = "Activo" },
                new() { vchCliente = "Taquería El Pastor", vchSegmento = "Taquería", vchZona = "Centro", vchVendedor = "María López", mVentaPeriodo = 22100, dcPctParticipacion = 7.7m, iDiasSinCompra = 2, vchEstado = "Activo" },
                new() { vchCliente = "Rest. Mirador", vchSegmento = "Restaurante", vchZona = "Centro", vchVendedor = "María López", mVentaPeriodo = 19800, dcPctParticipacion = 6.9m, iDiasSinCompra = 1, vchEstado = "Activo" },
                new() { vchCliente = "Fonda Doña Licha", vchSegmento = "Fonda", vchZona = "Sur", vchVendedor = "Carlos Ruiz", mVentaPeriodo = 15600, dcPctParticipacion = 5.4m, iDiasSinCompra = 3, vchEstado = "Activo" },
                new() { vchCliente = "Abarrotes La Esquina", vchSegmento = "Abarrotes", vchZona = "Oriente", vchVendedor = "Ana Mendoza", mVentaPeriodo = 13200, dcPctParticipacion = 4.6m, iDiasSinCompra = 4, vchEstado = "Activo" },
                new() { vchCliente = "Taquería Las Brasas", vchSegmento = "Taquería", vchZona = "Norte", vchVendedor = "Juan Pérez", mVentaPeriodo = 12100, dcPctParticipacion = 4.2m, iDiasSinCompra = 2, vchEstado = "Activo" },
                new() { vchCliente = "Comedor Sur Industrial", vchSegmento = "Comedor", vchZona = "Sur", vchVendedor = "Carlos Ruiz", mVentaPeriodo = 11800, dcPctParticipacion = 4.1m, iDiasSinCompra = 5, vchEstado = "Activo" },
                new() { vchCliente = "Rest. La Estación", vchSegmento = "Restaurante", vchZona = "Oriente", vchVendedor = "Ana Mendoza", mVentaPeriodo = 10900, dcPctParticipacion = 3.8m, iDiasSinCompra = 6, vchEstado = "Activo" }
            ],
            VentaPorSegmento =
            [
                new() { vchEtiqueta = "Taquerías", mValorPrincipal = 82000, mValorSecundario = 0, vchDetalle = "28.6% del periodo" },
                new() { vchEtiqueta = "Restaurantes", mValorPrincipal = 64000, mValorSecundario = 0, vchDetalle = "22.3%" },
                new() { vchEtiqueta = "Fondas", mValorPrincipal = 48000, mValorSecundario = 0, vchDetalle = "16.7%" },
                new() { vchEtiqueta = "Comedores", mValorPrincipal = 52000, mValorSecundario = 0, vchDetalle = "18.1%" },
                new() { vchEtiqueta = "Abarrotes", mValorPrincipal = 41450, mValorSecundario = 0, vchDetalle = "14.5%" }
            ],
            VentaPorZona =
            [
                new() { vchEtiqueta = "Centro", mValorPrincipal = 96500, mValorSecundario = 0, vchDetalle = "María López" },
                new() { vchEtiqueta = "Norte", mValorPrincipal = 81200, mValorSecundario = 0, vchDetalle = "Juan Pérez" },
                new() { vchEtiqueta = "Sur", mValorPrincipal = 54200, mValorSecundario = 0, vchDetalle = "Carlos Ruiz" },
                new() { vchEtiqueta = "Oriente", mValorPrincipal = 54550, mValorSecundario = 0, vchDetalle = "Ana Mendoza" }
            ],
            ClientesEnRiesgo =
            [
                new() { vchCliente = "Abarrotes San José", vchSegmento = "Abarrotes", vchZona = "Oriente", vchVendedor = "Ana Mendoza", mVentaPeriodo = 0, dcPctParticipacion = 0, iDiasSinCompra = 28, vchEstado = "EnRiesgo" },
                new() { vchCliente = "Rest. La Estación (suc. 2)", vchSegmento = "Restaurante", vchZona = "Centro", vchVendedor = "María López", mVentaPeriodo = 0, dcPctParticipacion = 0, iDiasSinCompra = 35, vchEstado = "EnRiesgo" },
                new() { vchCliente = "Taquería El Guero", vchSegmento = "Taquería", vchZona = "Sur", vchVendedor = "Carlos Ruiz", mVentaPeriodo = 0, dcPctParticipacion = 0, iDiasSinCompra = 31, vchEstado = "EnRiesgo" },
                new() { vchCliente = "Fonda El Portal", vchSegmento = "Fonda", vchZona = "Norte", vchVendedor = "Juan Pérez", mVentaPeriodo = 0, dcPctParticipacion = 0, iDiasSinCompra = 42, vchEstado = "Perdido" },
                new() { vchCliente = "Abarrotes Don Pepe", vchSegmento = "Abarrotes", vchZona = "Sur", vchVendedor = "Carlos Ruiz", mVentaPeriodo = 0, dcPctParticipacion = 0, iDiasSinCompra = 55, vchEstado = "Perdido" }
            ],
            Cohortes =
            [
                new() { vchMesAlta = "Jul 2026", iClientes = 18, dcPctActivosMes1 = 94, dcPctActivosMes3 = 78, dcPctActivosMes6 = 61 },
                new() { vchMesAlta = "Ago 2026", iClientes = 22, dcPctActivosMes1 = 91, dcPctActivosMes3 = 73, dcPctActivosMes6 = 0 },
                new() { vchMesAlta = "Sep 2026", iClientes = 15, dcPctActivosMes1 = 87, dcPctActivosMes3 = 0, dcPctActivosMes6 = 0 },
                new() { vchMesAlta = "Oct 2026", iClientes = 19, dcPctActivosMes1 = 89, dcPctActivosMes3 = 0, dcPctActivosMes6 = 0 },
                new() { vchMesAlta = "Nov 2026", iClientes = 14, dcPctActivosMes1 = 93, dcPctActivosMes3 = 0, dcPctActivosMes6 = 0 }
            ]
        };
    }

    /// <summary>Tab 5 — Bitácora IA y récords del negocio.</summary>
    public async Task<BitacoraIaRecordsMock> GetBitacoraIaAsync(CancellationToken ct = default)
    {
        await Task.Delay(200, ct);
        AsegurarEstadoInicial();

        return new BitacoraIaRecordsMock
        {
            mCostoIaAcumuladoMes = 4.82m,
            Analisis = _bitacoraAnalisis.OrderByDescending(a => a.dtGenerado).ToList(),
            Recomendaciones =
            [
                new()
                {
                    iIdRecomendacion = 1,
                    vchAccion = "+1,800 L Rompope en 15 días",
                    vchProducto = "Rompope 20L",
                    Estado = EstadoRecomendacionMock.Ejecutada,
                    dcImpactoPct = 12.4m,
                    vchMetrica = "Litros Rompope"
                },
                new()
                {
                    iIdRecomendacion = 2,
                    vchAccion = "Bajar merma Limón-Pepino a ≤4%",
                    vchProducto = "Limón-Pepino 10L",
                    Estado = EstadoRecomendacionMock.Aprobada,
                    dcImpactoPct = null,
                    vchMetrica = "% Merma ullage"
                },
                new()
                {
                    iIdRecomendacion = 3,
                    vchAccion = "Promo 3x2 Limón-Chía",
                    vchProducto = "Limón con Chía 20L",
                    Estado = EstadoRecomendacionMock.Pendiente,
                    dcImpactoPct = null,
                    vchMetrica = "Litros Limón-Chía"
                },
                new()
                {
                    iIdRecomendacion = 4,
                    vchAccion = "18 upsells línea temporada",
                    vchProducto = "Mix Horchata + Rompope",
                    Estado = EstadoRecomendacionMock.Descartada,
                    dcImpactoPct = null,
                    vchMetrica = "Clientes con upsell"
                }
            ],
            Records =
            [
                new()
                {
                    vchTitulo = "Mejor día de venta",
                    vchValor = "$62,480",
                    vchDetalle = "Viernes de quincena · Ruta Centro lideró",
                    dtFecha = DateTime.Today.AddDays(-11),
                    vchIcono = Icons.Material.Rounded.EmojiEvents
                },
                new()
                {
                    vchTitulo = "Mejor semana",
                    vchValor = "$312,900",
                    vchDetalle = "Semana Posadas · +18% vs promedio",
                    dtFecha = DateTime.Today.AddDays(-18),
                    vchIcono = Icons.Material.Rounded.CalendarMonth
                },
                new()
                {
                    vchTitulo = "Mayor ticket promedio",
                    vchValor = "$1,240",
                    vchDetalle = "María López · banquetes Rompope",
                    dtFecha = DateTime.Today.AddDays(-9),
                    vchIcono = Icons.Material.Rounded.ReceiptLong
                },
                new()
                {
                    vchTitulo = "Mejor efectividad",
                    vchValor = "91%",
                    vchDetalle = "Ruta Centro · 29/32 visitas con venta",
                    dtFecha = DateTime.Today.AddDays(-4),
                    vchIcono = Icons.Material.Rounded.Insights
                },
                new()
                {
                    vchTitulo = "Más litros en un día",
                    vchValor = "12,860 L",
                    vchDetalle = "Mix Horchata + Jamaica + Rompope",
                    dtFecha = DateTime.Today.AddDays(-11),
                    vchIcono = Icons.Material.Rounded.WaterDrop
                },
                new()
                {
                    vchTitulo = "Menor merma semanal",
                    vchValor = "1.8%",
                    vchDetalle = "Tras ajuste de carga Limón-Pepino",
                    dtFecha = DateTime.Today.AddDays(-25),
                    vchIcono = Icons.Material.Rounded.Recycling
                }
            ]
        };
    }

    /// <summary>Marca un análisis como útil / no útil.</summary>
    public Task MarcarAnalisisUtilAsync(int iIdAnalisis, bool util)
    {
        AsegurarEstadoInicial();
        var item = _bitacoraAnalisis.FirstOrDefault(a => a.iIdAnalisis == iIdAnalisis);
        if (item != null)
        {
            item.bUtil = util;
        }

        return Task.CompletedTask;
    }

    private void AsegurarEstadoInicial()
    {
        if (_estadoInicializado)
        {
            return;
        }

        _alertasPersistidas.AddRange(
        [
            new()
            {
                iIdAlerta = 1,
                vchSeveridad = "Alta",
                vchCategoria = "Merma",
                vchDescripcion = "Ruta Sur registra 7.6% de merma (ullage) en el rango (meta ≤ 3.5%).",
                vchAccion = "Atender"
            },
            new()
            {
                iIdAlerta = 2,
                vchSeveridad = "Media",
                vchCategoria = "Datos",
                vchDescripcion = "6 pedidos con precio unitario $0.00 o sin coordenada GPS válida.",
                vchAccion = "Atender"
            },
            new()
            {
                iIdAlerta = 3,
                vchSeveridad = "Media",
                vchCategoria = "GPS / Visita",
                vchDescripcion = "3 check-ins fuera de geocerca en Ruta Oriente (radio > 150 m).",
                vchAccion = "Atender"
            },
            new()
            {
                iIdAlerta = 4,
                vchSeveridad = "Media",
                vchCategoria = "Cobranza",
                vchDescripcion = "Cartera vencida $6,420: 4 clientes superan sus días de crédito.",
                vchAccion = "Atender"
            },
            new()
            {
                iIdAlerta = 5,
                vchSeveridad = "Info",
                vchCategoria = "Temporada",
                vchDescripcion = "Tendencia al alza en Rompope y Ponche; revisar stock y promos Posadas.",
                vchAccion = "Atender"
            }
        ]);

        _accionesPersistidas.AddRange(
        [
            new()
            {
                iIdRecomendacion = 1,
                vchMeta = "+1,800 L Rompope en 15 días",
                vchProducto = "Rompope 20L",
                vchSegmento = "Banquetes, fondas y taquerías con evento",
                vchMensajePromo = "Prueba Rompope Mirador: 1 bidón de degustación al 50% en tu primer pedido de temporada.",
                Estado = EstadoRecomendacionMock.Pendiente
            },
            new()
            {
                iIdRecomendacion = 2,
                vchMeta = "Bajar merma Limón-Pepino a ≤4%",
                vchProducto = "Limón-Pepino 10L",
                vchSegmento = "Ruta Sur / clima fresco",
                vchMensajePromo = "Carga reducida + swap sugerido a Horchata o Tamarindo según stock a bordo.",
                Estado = EstadoRecomendacionMock.Pendiente
            },
            new()
            {
                iIdRecomendacion = 3,
                vchMeta = "Colocar promo 3x2 Limón-Chía",
                vchProducto = "Limón con Chía 20L",
                vchSegmento = "Comedores industriales y abarrotes de alto volumen",
                vchMensajePromo = "3x2 esta quincena por cosecha de limón — aprovecha margen y mueve litros.",
                Estado = EstadoRecomendacionMock.Pendiente
            },
            new()
            {
                iIdRecomendacion = 4,
                vchMeta = "18 upsells de línea temporada",
                vchProducto = "Mix Horchata + Rompope",
                vchSegmento = "Restaurantes semanales activos sin Rompope",
                vchMensajePromo = "Ya confías en nuestra Horchata: suma Rompope para tus Posadas sin cambiar de proveedor.",
                Estado = EstadoRecomendacionMock.Pendiente
            }
        ]);

        _bitacoraAnalisis.AddRange(
        [
            new()
            {
                iIdAnalisis = 1,
                dtGenerado = DateTime.Now.AddMinutes(-12),
                vchTipo = "ResumenEjecutivo",
                vchAlcance = "Hoy · Todas las rutas",
                vchModelo = "gpt-mock-4o",
                mCostoEstimado = 0.08m,
                vchResumen = "Venta neta +7.8%; merma Sur 7.6%; priorizar Rompope y cobranza vencida."
            },
            new()
            {
                iIdAnalisis = 2,
                dtGenerado = DateTime.Today.AddHours(7).AddMinutes(40),
                vchTipo = "Mercado",
                vchAlcance = "Últimos 30 días",
                vchModelo = "gpt-mock-4o",
                mCostoEstimado = 0.42m,
                vchResumen = "Posadas + limón barato + frente frío → empujar Rompope, bajar Limón-Pepino.",
                bUtil = true
            },
            new()
            {
                iIdAnalisis = 3,
                dtGenerado = DateTime.Now.AddMinutes(-8),
                vchTipo = "Coaching",
                vchAlcance = "Equipo · Esta semana",
                vchModelo = "gpt-mock-4o",
                mCostoEstimado = 0.11m,
                vchResumen = "Centro sobresaliente; Sur requiere supervisión de merma y conversión."
            },
            new()
            {
                iIdAnalisis = 4,
                dtGenerado = DateTime.Today.AddDays(-7).AddHours(8),
                vchTipo = "Mercado",
                vchAlcance = "Últimos 30 días",
                vchModelo = "gpt-mock-4o",
                mCostoEstimado = 0.39m,
                vchResumen = "Upsell Rompope en 14 taquerías semanales sin línea temporada.",
                bUtil = true
            },
            new()
            {
                iIdAnalisis = 5,
                dtGenerado = DateTime.Today.AddDays(-3).AddHours(13),
                vchTipo = "Alertas",
                vchAlcance = "Hoy · Ruta Sur",
                vchModelo = "reglas+llm",
                mCostoEstimado = 0.05m,
                vchResumen = "Merma ullage y 2 pedidos sin GPS en Sur.",
                bUtil = false
            }
        ]);

        _estadoInicializado = true;
    }

    private static List<PuntoSerieTemporalMock> ConstruirSerieHoraria()
    {
        var horas = new[] { "07:00", "08:00", "09:00", "10:00", "11:00", "12:00", "13:00", "14:00", "15:00", "16:00", "17:00", "18:00", "19:00" };
        var ventas = new[] { 800m, 1600m, 2800m, 3900m, 5200m, 6100m, 5800m, 4900m, 4200m, 3600m, 3100m, 2400m, 1520m };
        var devol = new[] { 30m, 45m, 70m, 95m, 140m, 170m, 190m, 160m, 145m, 120m, 105m, 85m, 55m };
        var merma = new[] { 20m, 30m, 45m, 60m, 80m, 95m, 110m, 90m, 75m, 65m, 55m, 40m, 25m };
        var prev = new[] { 700m, 1400m, 2500m, 3600m, 4700m, 5600m, 5400m, 4500m, 4000m, 3300m, 2900m, 2200m, 1400m };

        return horas.Select((h, i) => new PuntoSerieTemporalMock
        {
            vchEtiqueta = h,
            mVenta = ventas[i],
            mDevolucion = devol[i],
            mMerma = merma[i],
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
                mDevolucion = Math.Round(venta * (0.02m + (decimal)rnd.NextDouble() * 0.02m), 0),
                mMerma = Math.Round(venta * (0.015m + (decimal)rnd.NextDouble() * 0.03m), 0),
                mPeriodoAnterior = Math.Round(venta * 0.92m, 0),
                iTotalPedidos = (int)(venta / 820m)
            });
        }

        return lista;
    }

    private static List<PrecioInsumoMock> ConstruirPreciosInsumo()
    {
        var insumos = new[] { "Limón", "Jamaica", "Tamarindo", "Azúcar" };
        var lista = new List<PrecioInsumoMock>();
        var rnd = new Random(7);
        for (var d = 6; d >= 0; d--)
        {
            var fecha = DateTime.Today.AddDays(-d).ToString("dd/MM");
            foreach (var insumo in insumos)
            {
                var basePrecio = insumo switch
                {
                    "Limón" => 18m,
                    "Jamaica" => 85m,
                    "Tamarindo" => 42m,
                    _ => 24m
                };
                lista.Add(new PrecioInsumoMock
                {
                    vchInsumo = insumo,
                    vchEtiquetaFecha = fecha,
                    mPrecio = Math.Round(basePrecio + rnd.Next(-3, 4), 1)
                });
            }
        }

        return lista;
    }
}
