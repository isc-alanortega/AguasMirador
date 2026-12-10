using System.Globalization;

using EngramaCoreStandar.Dapper.Results;

using AguasMirador.PWA.Modules.DashboardInteligencia.Models;
using AguasMirador.PWA.Modules.DashboardInteligencia.Utiles;
using AguasMirador.Share.DtoModels.DashboardInteligencia;
using AguasMirador.Share.Objects.DashboardInteligencia;

using MudBlazor;

namespace AguasMirador.PWA.Modules.DashboardInteligencia.Services;

/// <summary>
/// Servicio del dashboard ejecutivo conectado a la API real (<c>api/DashboardInteligencia</c>).
/// Mapea las filas tipadas de los SP (<c>vchTipoRegistro</c>) a los modelos de UI de los tabs 1-4.
/// Tab 5 (Bitácora IA) sigue en mock hasta poblar AnalisisIACache.
/// </summary>
public sealed class DashboardApiService
{
    private static readonly CultureInfo Cultura = CultureInfo.InvariantCulture;

    /// <summary>Orden de KPIs con dato real Handy (sin Cobranza/Merma tipada/Fill rate en 0).</summary>
    private static readonly string[] OrdenKpi =
    [
        "VENTA_NETA", "UNIDADES", "PEDIDOS", "CLIENTES", "VISITAS", "EFECTIVIDAD", "TICKET", "PROM_UNIDADES", "META"
    ];

    private readonly MainDashboardInteligencia _main;
    private readonly MockDashboardService? _mock;

    // Alertas marcadas como atendidas en la sesión (el API aún no expone un SP para cerrarlas)
    private readonly HashSet<long> _alertasAtendidas = new();
    private readonly List<AccionComercialMock> _accionesLocales = new();

    private IReadOnlyList<OpcionFiltroMock> _rutas = [new() { iId = 0, vchNombre = "Todas las rutas" }];
    private IReadOnlyList<OpcionFiltroMock> _vendedores = [new() { iId = 0, vchNombre = "Todos los vendedores" }];
    private bool _catalogoCargado;

    /// <summary>
    /// Se dispara cuando una consulta falla (bResult = false) para que la página muestre el snackbar.
    /// </summary>
    public event Action<SeverityMessage>? MensajeError;

    /// <summary>Último mensaje de severidad devuelto por la API.</summary>
    public SeverityMessage? UltimoMensaje => _main.UltimoMensaje;

    /// <summary>Rutas disponibles para filtros (dinámicas desde desempeño; mínimo «Todas»).</summary>
    public IReadOnlyList<OpcionFiltroMock> Rutas => _rutas;

    /// <summary>Vendedores disponibles para filtros (dinámicos desde desempeño; mínimo «Todos»).</summary>
    public IReadOnlyList<OpcionFiltroMock> Vendedores => _vendedores;

    /// <summary>Crea el servicio con el Main de dashboard y, opcionalmente, el mock para Tab 5.</summary>
    public DashboardApiService(MainDashboardInteligencia main, MockDashboardService? mock = null)
    {
        _main = main;
        _mock = mock;
    }

    /// <summary>Resuelve fechas efectivas y etiqueta visible según el selector rápido (copia del mock).</summary>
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
            case TipoPeriodoDashboard.Ultimos30Dias:
                filtro.dtFechaInicio = hoy.AddDays(-29);
                filtro.dtFechaFin = hoy;
                filtro.vchEtiquetaPeriodo = $"Últimos 30 días ({filtro.dtFechaInicio:dd/MM} – {hoy:dd/MM})";
                break;
            default:
                filtro.dtFechaInicio = personalizadoInicio?.Date ?? hoy.AddDays(-7);
                filtro.dtFechaFin = personalizadoFin?.Date ?? hoy;
                filtro.vchEtiquetaPeriodo = $"Personalizado ({filtro.dtFechaInicio:dd/MM} – {filtro.dtFechaFin:dd/MM})";
                break;
        }

        return filtro;
    }

    // ---------------------------------------------------------------------
    // Tab 1 — Estado General
    // ---------------------------------------------------------------------

    /// <summary>Tab 1 — consulta PostGetEstadoGeneral y mapea KPI/SERIE/RUTA/ALERTA.</summary>
    public async Task<EstadoGeneralMock> GetEstadoGeneralAsync(FiltroDashboardMock filtro, CancellationToken ct = default)
    {
        // Los combos de ruta/vendedor se alimentan de desempeño; se carga una vez si Tab 3 no ha corrido
        if (!_catalogoCargado)
        {
            await CargarCatalogosAsync(filtro);
        }

        var msg = await _main.PostGetEstadoGeneral(ADto(filtro));
        Notificar(msg);

        var filas = _main.LstEstadoGeneral;
        var esHoy = filtro.TipoPeriodo == TipoPeriodoDashboard.Hoy
                    || filtro.dtFechaInicio.Date == filtro.dtFechaFin.Date;

        var data = new EstadoGeneralMock
        {
            dtUltimaSyncHandy = DateTime.MinValue,
            bGranularidadPorHora = filas.FirstOrDefault()?.bGranularidadHora ?? esHoy,
            ResumenIa = new ResumenIaMock
            {
                vchTituloRango = filtro.vchEtiquetaPeriodo,
                dtUltimaGeneracion = DateTime.Now
            }
        };

        // Última sync UTC → hora local; 1900-01-01 significa "nunca"
        var sync = filas.Select(f => f.dtUltimaSyncUtc).DefaultIfEmpty(DateTime.MinValue).Max();
        if (sync.Year > 1900)
        {
            data.dtUltimaSyncHandy = DateTime.SpecifyKind(sync, DateTimeKind.Utc).ToLocalTime();
        }

        // KPIs en el orden definido; claves desconocidas se agregan al final
        var dias = (filtro.dtFechaFin.Date - filtro.dtFechaInicio.Date).Days + 1;
        var prevFin = filtro.dtFechaInicio.Date.AddDays(-1);
        var prevIni = prevFin.AddDays(-(dias - 1));
        var etiquetaVsAnterior = $"vs. {prevIni:dd/MM}–{prevFin:dd/MM} (misma duración)";

        var kpis = filas.Where(f => f.vchTipoRegistro == "KPI").ToList();
        foreach (var clave in OrdenKpi)
        {
            var fila = kpis.FirstOrDefault(k => k.vchClave == clave);
            if (fila is null) continue;
            // Meta en 0% sin MetaVenta no aporta; se omite de la UI
            if (clave == "META" && fila.mValor <= 0) continue;
            data.Kpis.Add(MapearKpi(fila, etiquetaVsAnterior));
        }

        foreach (var extra in kpis.Where(k => !OrdenKpi.Contains(k.vchClave)))
        {
            data.Kpis.Add(MapearKpi(extra, etiquetaVsAnterior));
        }

        // Promedio unidades/pedido calculado en cliente (solo unidades)
        var u = kpis.FirstOrDefault(k => k.vchClave is "UNIDADES" or "LITROS");
        var ped = kpis.FirstOrDefault(k => k.vchClave == "PEDIDOS");
        if (u is not null && ped is not null && ped.iEntero > 0 && !data.Kpis.Any(k => k.vchClave == "PROM_UNIDADES"))
        {
            var prom = new KpiPulsoMock
            {
                vchTitulo = "Unidades por pedido",
                vchValorPrincipal = (u.dcValor / ped.iEntero).ToString("N1", Cultura),
                vchSubtitulo = "promedio del periodo",
                vchEtiquetaContextual = "unidades ÷ pedidos",
                vchClave = "PROM_UNIDADES",
                vchIcono = Icons.Material.Rounded.Scale,
                vchColorAccent = "#0284C7",
                vchAyuda = DashboardMetricHelp.ForKpi("PROM_UNIDADES")
            };
            var idx = -1;
            for (var i = 0; i < data.Kpis.Count; i++)
            {
                if (data.Kpis[i].vchClave == "TICKET") { idx = i; break; }
            }
            if (idx >= 0) data.Kpis.Insert(idx + 1, prom);
            else data.Kpis.Add(prom);
        }

        // SERIE en orden cronológico (SQL GROUP BY no garantiza orden; iEntero = día/hora ordinal)
        foreach (var s in filas
            .Where(f => f.vchTipoRegistro == "SERIE")
            .OrderBy(OrdenCronologicoSerie))
        {
            // Etiqueta corta para el eje X (dd/MM o HH:00)
            var etiqueta = s.vchEtiqueta?.Trim() ?? string.Empty;
            if (etiqueta.Length > 5 && etiqueta.Contains('/'))
            {
                var partes = etiqueta.Split('/');
                if (partes.Length >= 2)
                {
                    etiqueta = $"{partes[0]}/{partes[1]}";
                }
            }

            data.SerieVentasDevoluciones.Add(new PuntoSerieTemporalMock
            {
                vchEtiqueta = etiqueta,
                mVenta = s.mValor,
                mDevolucion = s.mValorSecundario,
                mMerma = s.dcValor,
                mPeriodoAnterior = 0,
                iTotalPedidos = s.iEntero
            });
        }

        // RUTA: venta (principal), merma solo si tipada
        foreach (var r in filas.Where(f => f.vchTipoRegistro == "RUTA"))
        {
            var detalle = r.vchSubtitulo ?? string.Empty;
            if (r.mValorSecundario > 0)
            {
                detalle = string.IsNullOrWhiteSpace(detalle)
                    ? $"merma {Dinero(r.mValorSecundario)}"
                    : $"{detalle} · merma {Dinero(r.mValorSecundario)}";
            }

            data.VentasPorRuta.Add(new BarraComparativaMock
            {
                vchEtiqueta = r.vchEtiqueta,
                mValorPrincipal = r.mValor,
                mValorSecundario = r.mValorSecundario,
                vchDetalle = detalle
            });
        }

        foreach (var a in filas.Where(f => f.vchTipoRegistro == "ALERTA"))
        {
            data.Alertas.Add(new AlertaOperativaMock
            {
                iIdAlerta = unchecked((int)a.iIdAlerta),
                vchSeveridad = string.IsNullOrWhiteSpace(a.vchSeveridad) ? "Info" : a.vchSeveridad,
                vchCategoria = a.vchCategoria,
                vchDescripcion = a.vchDescripcion,
                Estado = _alertasAtendidas.Contains(a.iIdAlerta) ? EstadoAlertaMock.Atendida : MapearEstadoAlerta(a.vchEstadoAlerta),
                vchAccion = "Atender"
            });
        }

        // Narrativa + alertas locales después de mapear ranking/ALERTA del SP
        CompletarResumenLocal(data, filtro);

        return data;
    }

    /// <summary>Marca una alerta como atendida en la sesión (sin SP de cierre todavía).</summary>
    public Task AtenderAlertaAsync(int iIdAlerta)
    {
        _alertasAtendidas.Add(iIdAlerta);
        return Task.CompletedTask;
    }

    // ---------------------------------------------------------------------
    // Tab 2 — Análisis de Mercado
    // ---------------------------------------------------------------------

    /// <summary>Tab 2 — mercado con el filtro global (sabor+presentación separados, solo unidades).</summary>
    public Task<AnalisisMercadoMock> GetAnalisisMercadoAsync(FiltroDashboardMock filtro, CancellationToken ct = default)
        => GetAnalisisMercadoAsync(HorizonteMercado.Ultimos30Dias, false, filtro, ct);

    /// <summary>Tab 2 — consulta PostGetMetricasMercado (SABOR/GIRO); secciones IA quedan vacías.</summary>
    public async Task<AnalisisMercadoMock> GetAnalisisMercadoAsync(
        HorizonteMercado horizonte,
        bool regenerar,
        FiltroDashboardMock? filtro = null,
        CancellationToken ct = default)
    {
        _ = regenerar;
        _ = ct;
        DtoGetDashboardFiltro dto;
        if (filtro is not null)
        {
            dto = ADto(filtro);
        }
        else
        {
            var hoy = DateTime.Today;
            var (inicio, fin) = horizonte switch
            {
                HorizonteMercado.Ultimos90Dias => (hoy.AddDays(-89), hoy),
                HorizonteMercado.ComparativaAnioAnterior => (hoy.AddYears(-1).AddDays(-29), hoy.AddYears(-1)),
                _ => (hoy.AddDays(-29), hoy)
            };
            dto = new DtoGetDashboardFiltro { dtFechaInicio = inicio, dtFechaFin = fin };
        }

        var msg = await _main.PostGetMetricasMercado(dto);
        Notificar(msg);

        var filas = _main.LstMetricasMercado;
        var data = new AnalisisMercadoMock
        {
            Horizonte = horizonte,
            dtUltimoEstudio = DateTime.Now
        };

        // Mantener sabor + presentación separados (rendimiento real por formato)
        var ventaSaborTotal = filas.Where(f => f.vchTipoRegistro == "SABOR").Sum(x => x.mVenta);
        var sabores = filas
            .Where(f => f.vchTipoRegistro == "SABOR")
            .Select(f =>
            {
                var pctMerma = f.mVenta == 0 ? 0 : f.mMerma / f.mVenta * 100m;
                var pctDevolucion = f.mVenta == 0 ? 0 : f.mDevolucion / f.mVenta * 100m;
                return new SaborRentabilidadMock
                {
                    vchSabor = f.vchSabor,
                    vchPresentacion = f.vchPresentacion,
                    dcLitrosVendidos = f.dcLitros, // unidades (contrato histórico)
                    mVenta = f.mVenta,
                    dcPctParticipacion = ventaSaborTotal == 0 ? 0 : Math.Round(f.mVenta / ventaSaborTotal * 100m, 1),
                    dcPctMerma = Math.Round(pctMerma, 1),
                    dcPctDevolucion = Math.Round(pctDevolucion, 1),
                    vchTendencia = f.mMerma == 0 && f.mDevolucion == 0
                        ? "OK"
                        : (pctMerma > 5m ? "Bajando" : (pctMerma < 2m ? "Subiendo" : "Estable"))
                };
            })
            .OrderByDescending(s => s.dcLitrosVendidos)
            .ToList();

        foreach (var s in sabores)
        {
            data.Sabores.Add(s);
        }

        // GIRO: top 3 como tarjetas informativas de venta por giro de cliente
        foreach (var g in filas.Where(f => f.vchTipoRegistro == "GIRO").OrderByDescending(f => f.mVenta).Take(3))
        {
            data.Oportunidades.Add(new OportunidadMercadoMock
            {
                vchTitulo = "Venta por giro",
                vchEtiqueta = g.vchGiro,
                vchIcono = Icons.Material.Rounded.Storefront,
                vchCuerpo = $"{g.vchGiro}: {Dinero(g.mVenta)} vendidos en el periodo."
            });
        }

        foreach (var a in _accionesLocales)
        {
            data.PlanAccion.Add(a);
        }

        return data;
    }

    /// <summary>Aprueba/descarta una acción del plan comercial (estado local; sin SP aún).</summary>
    public Task CambiarEstadoAccionAsync(int iIdRecomendacion, EstadoRecomendacionMock estado)
    {
        var accion = _accionesLocales.FirstOrDefault(a => a.iIdRecomendacion == iIdRecomendacion);
        if (accion != null)
        {
            accion.Estado = estado;
        }

        return Task.CompletedTask;
    }

    // ---------------------------------------------------------------------
    // Tab 3 — Desempeño
    // ---------------------------------------------------------------------

    /// <summary>Alias solicitado por el contrato: delega en <see cref="GetDesempenoAsync"/>.</summary>
    public Task<DesempenoEquipoMock> GetDesempenoEquipoAsync(
        FiltroDashboardMock filtro,
        CriterioRankingDesempeno criterio,
        CancellationToken ct = default) => GetDesempenoAsync(filtro, criterio, ct);

    /// <summary>Tab 3 — consulta PostGetDesempeno y mapea VENDEDOR/MOTIVO.</summary>
    public async Task<DesempenoEquipoMock> GetDesempenoAsync(
        FiltroDashboardMock filtro,
        CriterioRankingDesempeno criterio,
        CancellationToken ct = default)
    {
        var msg = await _main.PostGetDesempeno(ADto(filtro));
        Notificar(msg);

        var filas = _main.LstDesempeno;
        // Con filtros vacíos el resultado representa el universo completo: sirve para los combos
        if (filtro.iIdRuta == 0 && filtro.iIdVendedor == 0)
        {
            ReconstruirCatalogos(filas);
        }

        var tabla = filas
            .Where(f => f.vchTipoRegistro == "VENDEDOR")
            .Select(f => new DesempenoVendedorMock
            {
                iIdVendedor = f.iIdVendedor,
                iIdRuta = f.iIdRuta,
                vchVendedor = f.vchVendedor,
                vchRuta = f.vchRuta,
                iClientesVisitados = f.iClientesVisitados,
                iClientesAsignados = f.iClientesAsignados,
                iPedidos = f.iPedidos,
                mVenta = f.mVenta,
                mMeta = f.mMeta,
                dcPctAvanceMeta = f.dcPctAvanceMeta,
                dcEfectividadPct = f.dcEfectividadPct,
                mTicketPromedio = f.mTicketPromedio,
                mMerma = f.mMerma,
                dcPctMerma = f.dcPctMerma,
                mDevolucion = f.mDevolucion,
                mCobranza = f.mCobranza,
                iMinutosVisitaPromedio = f.iMinutosVisitaPromedio,
                dcPctGeocercaOk = f.dcPctGeocercaOk,
                dcKmRecorridos = f.dcKmRecorridos,
                vchSemaforo = string.IsNullOrWhiteSpace(f.vchSemaforo) ? "En ritmo" : f.vchSemaforo
            })
            .ToList();

        tabla = criterio switch
        {
            CriterioRankingDesempeno.MayorEfectividad => tabla.OrderByDescending(x => x.dcEfectividadPct).ToList(),
            CriterioRankingDesempeno.MenorMerma => tabla.OrderBy(x => x.dcPctMerma).ToList(),
            CriterioRankingDesempeno.MayorCobranza => tabla.OrderByDescending(x => x.mCobranza).ToList(),
            _ => tabla.OrderByDescending(x => x.mVenta).ToList()
        };

        var lider = tabla.FirstOrDefault();
        var focoIndividual = filtro.iIdVendedor > 0 && lider != null;
        var cola = tabla.OrderBy(x => x.dcEfectividadPct).FirstOrDefault();

        var data = new DesempenoEquipoMock
        {
            TablaDesempeno = tabla,
            CoachingIa = new ResumenIaMock
            {
                vchTituloRango = focoIndividual
                    ? $"Coaching · {lider!.vchVendedor} · {filtro.vchEtiquetaPeriodo}"
                    : $"Diagnóstico de equipo · {filtro.vchEtiquetaPeriodo}",
                dtUltimaGeneracion = DateTime.Now,
                vchComoEstuvoLaVenta = lider is null
                    ? "Sin vendedores con visitas/pedidos en el periodo filtrado."
                    : $"{lider.vchVendedor} lidera con {Dinero(lider.mVenta)} y {lider.iPedidos} pedidos · efectividad {lider.dcEfectividadPct:0}%.",
                vchQueLlamoLaAtencion = cola is null || ReferenceEquals(cola, lider)
                    ? "El ranking se ve homogéneo; revisa motivos sin venta del periodo."
                    : $"{cola.vchVendedor} tiene la menor efectividad ({cola.dcEfectividadPct:0}%) con {cola.iPedidos} pedidos.",
                vchQueConvieneHacer = "Abre el detalle del vendedor (clic en la fila) para ver carga por producto y tickets. Prioriza acompañamiento donde efectividad o ticket bajen."
            }
        };

        var tieneMeta = lider is not null && lider.mMeta > 0;
        data.KpisEquipo.Add(new KpiPulsoMock
        {
            vchTitulo = focoIndividual ? "Venta del vendedor" : "Líder del periodo",
            vchValorPrincipal = lider is null ? "—" : Dinero(lider.mVenta),
            vchSubtitulo = lider is null
                ? "Sin datos"
                : (tieneMeta
                    ? $"{lider!.vchVendedor} · meta {lider.dcPctAvanceMeta:0}%"
                    : $"{lider!.vchVendedor} · sin MetaVenta cargada"),
            dcVariacionPct = tieneMeta ? lider!.dcPctAvanceMeta - 100m : 0,
            bMostrarVariacion = tieneMeta,
            vchEtiquetaContextual = tieneMeta ? "vs. meta cargada" : "sin meta — no hay % comparable",
            vchIcono = Icons.Material.Rounded.EmojiEvents,
            vchColorAccent = "#F27A1A",
            vchAyuda = "Vendedor con mayor venta en el periodo. El chip ±% solo aparece si hay MetaVenta; si no, no se inventa -100%."
        });
        data.KpisEquipo.Add(new KpiPulsoMock
        {
            vchTitulo = "Efectividad promedio",
            vchValorPrincipal = tabla.Count == 0 ? "—" : $"{tabla.Average(x => x.dcEfectividadPct):0}%",
            vchSubtitulo = "visitas efectivas / totales",
            bMostrarVariacion = false,
            vchEtiquetaContextual = "dato del periodo (no es variación)",
            vchIcono = Icons.Material.Rounded.Insights,
            vchColorAccent = "#0284C7",
            vchAyuda = DashboardMetricHelp.ForKpi("EFECTIVIDAD")
        });
        var visitados = tabla.Sum(x => x.iClientesVisitados);
        var programados = tabla.Sum(x => x.iClientesAsignados);
        data.KpisEquipo.Add(new KpiPulsoMock
        {
            vchTitulo = programados > 0 ? "Cumplimiento visitas" : "Clientes visitados",
            // Sin VisitaProgramada no mostramos «N / 0» (cero estructural)
            vchValorPrincipal = tabla.Count == 0
                ? "—"
                : (programados > 0 ? $"{visitados} / {programados}" : visitados.ToString("N0", Cultura)),
            vchSubtitulo = programados > 0 ? "visitados / programados" : "visitas reales del periodo",
            bMostrarVariacion = false,
            vchEtiquetaContextual = programados == 0
                ? "sin VisitaProgramada — solo visitados"
                : "calendarEvent / programación",
            vchIcono = Icons.Material.Rounded.Map,
            vchColorAccent = "#5E9E28",
            vchAyuda = "Clientes visitados (Handy visit). El denominador programados solo aparece si hay VisitaProgramada."
        });
        var pedidosEquipo = tabla.Sum(x => x.iPedidos);
        data.KpisEquipo.Add(new KpiPulsoMock
        {
            vchTitulo = "Pedidos del equipo",
            vchValorPrincipal = tabla.Count == 0 ? "—" : pedidosEquipo.ToString("N0", Cultura),
            vchSubtitulo = tabla.Count == 0
                ? "Sin datos"
                : $"Venta {Dinero(tabla.Sum(x => x.mVenta))} · ticket prom. {Dinero(tabla.Average(x => x.mTicketPromedio))}",
            bMostrarVariacion = false,
            vchEtiquetaContextual = "dato real de Pedido (no km/cobranza)",
            vchIcono = Icons.Material.Rounded.ShoppingBag,
            vchColorAccent = "#F27A1A",
            vchAyuda = "Suma de pedidos y venta del ranking. Km/cobranza no se muestran como KPI porque Handy aún no alimenta esas tablas."
        });

        foreach (var x in tabla)
        {
            var etiquetaRuta = string.IsNullOrWhiteSpace(x.vchRuta)
                               || x.vchRuta.Equals("Ruta 0", StringComparison.OrdinalIgnoreCase)
                ? x.vchVendedor
                : x.vchRuta;
            data.VentaVsMermaPorRuta.Add(new BarraComparativaMock
            {
                vchEtiqueta = etiquetaRuta,
                mValorPrincipal = x.mVenta,
                mValorSecundario = x.mMerma,
                vchDetalle = x.mMeta > 0
                    ? $"{x.vchVendedor} · meta {x.dcPctAvanceMeta:0}%"
                    : $"{x.vchVendedor} · sin meta"
            });
        }

        // MOTIVO: la cantidad va en el valor principal (visitas sin venta)
        foreach (var m in filas.Where(f => f.vchTipoRegistro == "MOTIVO").OrderByDescending(f => f.iCantidadMotivo))
        {
            data.MotivosSinVenta.Add(new BarraComparativaMock
            {
                vchEtiqueta = m.vchMotivoSinVenta,
                mValorPrincipal = m.iCantidadMotivo,
                mValorSecundario = 0,
                vchDetalle = $"{m.iCantidadMotivo} visitas"
            });
        }

        return data;
    }

    // ---------------------------------------------------------------------
    // Tab 4 — Clientes y Crecimiento (API real)
    // ---------------------------------------------------------------------

    /// <summary>Tab 4 — consulta PostGetClientesCrecimiento y mapea KPI/PARETO/SEGMENTO/ZONA/RIESGO/COHORTE.</summary>
    public async Task<ClientesCrecimientoMock> GetClientesCrecimientoAsync(FiltroDashboardMock filtro, CancellationToken ct = default)
    {
        _ = ct;
        var msg = await _main.PostGetClientesCrecimiento(ADto(filtro));
        Notificar(msg);

        var filas = _main.LstClientesCrecimiento;
        var data = new ClientesCrecimientoMock();

        foreach (var f in filas.Where(x => x.vchTipoRegistro == "KPI"))
        {
            data.Kpis.Add(MapearKpiCliente(f));
            // ACTIVOS = clientes con venta; total para paginar Pareto de 20 en 20.
            if (string.Equals(f.vchClave, "ACTIVOS", StringComparison.OrdinalIgnoreCase))
            {
                data.iTotalPareto = f.iEntero;
            }
        }

        // Primera página Pareto vía SP paginado (incluye iIdCliente y total RESUMEN).
        var (pagina0, totalPareto) = await GetClientesParetoPageAsync(filtro, offset: 0, pageSize: 20, busqueda: null, ct: ct);
        data.ParetoTop20 = pagina0.ToList();
        if (totalPareto > 0)
        {
            data.iTotalPareto = totalPareto;
        }
        else if (data.iTotalPareto <= 0)
        {
            data.iTotalPareto = data.ParetoTop20.Count;
        }

        foreach (var f in filas.Where(x => x.vchTipoRegistro == "SEGMENTO").OrderByDescending(x => x.mValor))
        {
            data.VentaPorSegmento.Add(new BarraComparativaMock
            {
                vchEtiqueta = f.vchEtiqueta,
                mValorPrincipal = f.mValor,
                mValorSecundario = 0,
                vchDetalle = $"{f.dcValor:0.0}% de la venta"
            });
        }

        foreach (var f in filas.Where(x => x.vchTipoRegistro == "ZONA").OrderByDescending(x => x.mValor))
        {
            data.VentaPorZona.Add(new BarraComparativaMock
            {
                vchEtiqueta = f.vchEtiqueta,
                mValorPrincipal = f.mValor,
                mValorSecundario = 0,
                vchDetalle = $"{f.dcValor:0.0}% de la venta"
            });
        }

        foreach (var f in filas.Where(x => x.vchTipoRegistro == "RIESGO").OrderByDescending(x => x.iEntero))
        {
            data.ClientesEnRiesgo.Add(new ClienteCrecimientoMock
            {
                iIdCliente = f.iIdEntidad,
                vchCliente = f.vchEtiqueta,
                vchSegmento = f.vchSegmento,
                vchZona = f.vchZona,
                vchVendedor = f.vchVendedor,
                mVentaPeriodo = f.mValor,
                iDiasSinCompra = f.iEntero,
                vchEstado = string.IsNullOrWhiteSpace(f.vchEstado) ? "EnRiesgo" : f.vchEstado
            });
        }

        foreach (var f in filas.Where(x => x.vchTipoRegistro == "COHORTE"))
        {
            data.Cohortes.Add(new CohorteRetencionMock
            {
                vchMesAlta = f.vchEtiqueta,
                iClientes = f.iEntero,
                dcPctActivosMes1 = f.dcValor,
                dcPctActivosMes3 = f.dcValorSecundario,
                // mValor guarda % mes 6 (cohorte)
                dcPctActivosMes6 = f.mValor
            });
        }

        return data;
    }

    /// <summary>
    /// Página del ranking Pareto (mismo orden por venta). Opcional <paramref name="busqueda"/> por nombre.
    /// </summary>
    public async Task<(IReadOnlyList<ClienteCrecimientoMock> Filas, int Total)> GetClientesParetoPageAsync(
        FiltroDashboardMock filtro,
        int offset,
        int pageSize = 20,
        string? busqueda = null,
        CancellationToken ct = default)
    {
        _ = ct;
        var baseDto = ADto(filtro);
        var dto = new DtoGetClientesPareto
        {
            iIdEmpresa = baseDto.iIdEmpresa,
            dtFechaInicio = baseDto.dtFechaInicio,
            dtFechaFin = baseDto.dtFechaFin,
            iIdRuta = baseDto.iIdRuta,
            iIdVendedor = baseDto.iIdVendedor,
            iOffset = offset < 0 ? 0 : offset,
            iPageSize = pageSize <= 0 ? 20 : pageSize,
            vchBusqueda = busqueda?.Trim() ?? string.Empty
        };

        var msg = await _main.PostGetClientesPareto(dto);
        Notificar(msg);

        var filas = _main.LstClientesPareto;
        var total = filas.FirstOrDefault(x => x.vchTipoRegistro == "RESUMEN")?.iEntero ?? 0;
        var pagina = filas
            .Where(x => x.vchTipoRegistro == "PARETO")
            .OrderByDescending(x => x.mValor)
            .ThenBy(x => x.iIdEntidad)
            .Select(MapearClientePareto)
            .ToList();

        return (pagina, total);
    }

    /// <summary>Mapea una fila PARETO del SP a modelo de tabla.</summary>
    private static ClienteCrecimientoMock MapearClientePareto(ClientesCrecimientoRow f) => new()
    {
        iIdCliente = f.iIdEntidad,
        vchCliente = f.vchEtiqueta,
        vchSegmento = f.vchSegmento,
        vchZona = f.vchZona,
        vchVendedor = f.vchVendedor,
        mVentaPeriodo = f.mValor,
        dcPctParticipacion = f.dcValor,
        iDiasSinCompra = f.iEntero,
        vchEstado = string.IsNullOrWhiteSpace(f.vchEstado) ? "Activo" : f.vchEstado
    };

    /// <summary>
    /// Tab 5 — sin AnalisisIACache poblado se devuelve vacío (evita mostrar demo como si fuera real).
    /// </summary>
    public Task<BitacoraIaRecordsMock> GetBitacoraIaAsync(CancellationToken ct = default)
    {
        _ = ct;
        _ = _mock;
        return Task.FromResult(new BitacoraIaRecordsMock());
    }

    /// <summary>KPI de clientes (conteos enteros) con ayuda contextual.</summary>
    private static KpiPulsoMock MapearKpiCliente(ClientesCrecimientoRow f)
    {
        var (icono, color) = f.vchClave switch
        {
            "ACTIVOS" => (Icons.Material.Rounded.Storefront, "#5E9E28"),
            "NUEVOS" => (Icons.Material.Rounded.PersonAdd, "#F27A1A"),
            "RIESGO" => (Icons.Material.Rounded.WarningAmber, "#D99B00"),
            "PERDIDOS" => (Icons.Material.Rounded.PersonOff, "#C23B4A"),
            _ => (Icons.Material.Rounded.Groups, "#F27A1A")
        };

        return new KpiPulsoMock
        {
            vchTitulo = string.IsNullOrWhiteSpace(f.vchEtiqueta) ? f.vchClave : f.vchEtiqueta,
            vchValorPrincipal = f.iEntero.ToString("N0"),
            vchSubtitulo = f.vchSubtitulo,
            bMostrarVariacion = false,
            vchEtiquetaContextual = "conteo del periodo (no es variación %)",
            vchClave = f.vchClave,
            vchIcono = icono,
            vchColorAccent = color,
            vchAyuda = DashboardMetricHelp.ForKpiCliente(f.vchClave)
        };
    }

    // ---------------------------------------------------------------------
    // Helpers privados
    // ---------------------------------------------------------------------

    /// <summary>Convierte el filtro de UI en el DTO compartido (fechas DATE; sin horas).</summary>
    private static DtoGetDashboardFiltro ADto(FiltroDashboardMock filtro) => new()
    {
        dtFechaInicio = filtro.dtFechaInicio.Date,
        dtFechaFin = filtro.dtFechaFin.Date,
        iIdRuta = filtro.iIdRuta,
        iIdVendedor = filtro.iIdVendedor
    };

    /// <summary>Notifica a la página solo cuando la consulta falla con mensaje.</summary>
    private void Notificar(SeverityMessage msg)
    {
        if (!msg.bResult && !string.IsNullOrWhiteSpace(msg.vchMessage))
        {
            MensajeError?.Invoke(msg);
        }
    }

    /// <summary>Carga una vez el desempeño sin filtros de ruta/vendedor para poblar los combos.</summary>
    private async Task CargarCatalogosAsync(FiltroDashboardMock filtro)
    {
        _catalogoCargado = true;
        var dto = ADto(filtro);
        dto.iIdRuta = 0;
        dto.iIdVendedor = 0;
        await _main.PostGetDesempeno(dto);
        ReconstruirCatalogos(_main.LstDesempeno);
    }

    /// <summary>Reconstruye Rutas/Vendedores desde filas VENDEDOR; siempre conserva la opción 0.</summary>
    private void ReconstruirCatalogos(IEnumerable<DesempenoVendedorRutaRow> filas)
    {
        var vendedores = filas.Where(f => f.vchTipoRegistro == "VENDEDOR").ToList();
        _catalogoCargado = true;

        var rutas = new List<OpcionFiltroMock> { new() { iId = 0, vchNombre = "Todas las rutas" } };
        rutas.AddRange(vendedores
            .Where(f => f.iIdRuta > 0)
            .GroupBy(f => f.iIdRuta)
            .Select(g => new OpcionFiltroMock { iId = g.Key, vchNombre = g.First().vchRuta })
            .OrderBy(o => o.vchNombre));
        _rutas = rutas;

        var lista = new List<OpcionFiltroMock> { new() { iId = 0, vchNombre = "Todos los vendedores" } };
        lista.AddRange(vendedores
            .Where(f => f.iIdVendedor > 0)
            .GroupBy(f => f.iIdVendedor)
            .Select(g => new OpcionFiltroMock { iId = g.Key, vchNombre = g.First().vchVendedor })
            .OrderBy(o => o.vchNombre));
        _vendedores = lista;
    }

    private static EstadoAlertaMock MapearEstadoAlerta(string estado) => estado switch
    {
        "Atendida" => EstadoAlertaMock.Atendida,
        "Descartada" => EstadoAlertaMock.Descartada,
        _ => EstadoAlertaMock.Abierta
    };

    /// <summary>
    /// Narrativa local (sin LLM) + alertas operativas derivadas de KPIs/ranking
    /// cuando aún no hay filas en TAMIA.Alerta.
    /// </summary>
    private void CompletarResumenLocal(EstadoGeneralMock data, FiltroDashboardMock filtro)
    {
        var venta = data.Kpis.FirstOrDefault(k => k.vchClave == "VENTA_NETA");
        var unidades = data.Kpis.FirstOrDefault(k => k.vchClave is "UNIDADES" or "LITROS");
        var pedidos = data.Kpis.FirstOrDefault(k => k.vchClave == "PEDIDOS");
        var efectividad = data.Kpis.FirstOrDefault(k => k.vchClave == "EFECTIVIDAD");
        var ticket = data.Kpis.FirstOrDefault(k => k.vchClave == "TICKET");
        var top = data.VentasPorRuta.OrderByDescending(x => x.mValorPrincipal).FirstOrDefault();
        var totalRutas = data.VentasPorRuta.Sum(x => x.mValorPrincipal);

        data.ResumenIa.vchTituloRango = filtro.vchEtiquetaPeriodo;
        data.ResumenIa.dtUltimaGeneracion = DateTime.Now;
        data.ResumenIa.vchComoEstuvoLaVenta = venta is null
            ? "Sin venta neta en el periodo filtrado."
            : $"Venta neta {venta.vchValorPrincipal}" +
              (unidades is null ? string.Empty : $" · {unidades.vchValorPrincipal} unidades") +
              (pedidos is null ? string.Empty : $" · {pedidos.vchValorPrincipal} pedidos") +
              (venta.bMostrarVariacion ? $" ({venta.dcVariacionPct:+0.0;-0.0} % vs periodo anterior)." : ".");

        data.ResumenIa.vchQueLlamoLaAtencion = top is null
            ? "Todavía no hay ranking de vendedores en este filtro."
            : $"{top.vchEtiqueta} concentra {Dinero(top.mValorPrincipal)}" +
              (totalRutas > 0 ? $" ({top.mValorPrincipal / totalRutas * 100m:0} % del ranking)." : ".") +
              (efectividad is null ? string.Empty : $" Efectividad del periodo: {efectividad.vchValorPrincipal}.");

        data.ResumenIa.vchQueConvieneHacer =
            "Revisa el detalle de producto (mercado) y de ruta (desempeño) para validar carga por sabor/presentación. " +
            "Si el periodo se ve corto, amplía a 30 días o al último tramo sincronizado de pedidos.";

        // Alertas locales solo si el SP no trajo filas ALERTA
        if (data.Alertas.Count > 0) return;

        var id = -1;
        if (venta is not null && venta.bMostrarVariacion && venta.dcVariacionPct <= -15m)
        {
            data.Alertas.Add(new AlertaOperativaMock
            {
                iIdAlerta = id--,
                vchSeveridad = venta.dcVariacionPct <= -30m ? "Alta" : "Media",
                vchCategoria = "Venta",
                vchDescripcion = $"La venta neta cayó {venta.dcVariacionPct:0.0}% vs el periodo anterior de igual duración.",
                vchAccion = "Revisar periodo / sync"
            });
        }

        if (efectividad is not null &&
            decimal.TryParse(efectividad.vchValorPrincipal.TrimEnd('%'), NumberStyles.Any, Cultura, out var pctEf) &&
            pctEf > 0 && pctEf < 45m)
        {
            data.Alertas.Add(new AlertaOperativaMock
            {
                iIdAlerta = id--,
                vchSeveridad = pctEf < 30m ? "Alta" : "Media",
                vchCategoria = "Efectividad",
                vchDescripcion = $"Efectividad de visitas en {pctEf:0}% — conviene revisar motivos sin venta y acompañar rutas bajas.",
                vchAccion = "Ver desempeño"
            });
        }

        if (top is not null && totalRutas > 0 && top.mValorPrincipal / totalRutas >= 0.45m && data.VentasPorRuta.Count >= 3)
        {
            data.Alertas.Add(new AlertaOperativaMock
            {
                iIdAlerta = id--,
                vchSeveridad = "Info",
                vchCategoria = "Concentración",
                vchDescripcion = $"{top.vchEtiqueta} concentra ≥45% de la venta del ranking. Revisa dependencia de un solo vendedor.",
                vchAccion = "Ver rutas"
            });
        }

        if (ticket is not null && pedidos is not null)
        {
            // Nada extra: ticket ya está en KPIs; se deja para futuras reglas de umbral
        }
    }

    /// <summary>Drill-down sabor/presentación (solo unidades).</summary>
    public async Task<IList<DashboardDetalleRow>> GetProductoDetalleAsync(
        FiltroDashboardMock filtro, string sabor, string presentacion, CancellationToken ct = default)
    {
        _ = ct;
        var msg = await _main.PostGetProductoDetalle(new DtoGetProductoDetalle
        {
            dtFechaInicio = filtro.dtFechaInicio.Date,
            dtFechaFin = filtro.dtFechaFin.Date,
            iIdRuta = filtro.iIdRuta,
            iIdVendedor = filtro.iIdVendedor,
            vchSabor = sabor ?? string.Empty,
            vchPresentacion = presentacion ?? string.Empty
        });
        Notificar(msg);
        return _main.LstDetalle.ToList();
    }

    /// <summary>Drill-down ruta/vendedor.</summary>
    public async Task<IList<DashboardDetalleRow>> GetRutaDetalleAsync(
        FiltroDashboardMock filtro, int iIdRuta, int iIdVendedor, CancellationToken ct = default)
    {
        _ = ct;
        var msg = await _main.PostGetRutaDetalle(new DtoGetRutaDetalle
        {
            dtFechaInicio = filtro.dtFechaInicio.Date,
            dtFechaFin = filtro.dtFechaFin.Date,
            iIdRuta = iIdRuta,
            iIdVendedor = iIdVendedor
        });
        Notificar(msg);
        return _main.LstDetalle.ToList();
    }

    /// <summary>Ticket de un pedido.</summary>
    public async Task<IList<DashboardDetalleRow>> GetPedidoTicketAsync(int iIdPedido, CancellationToken ct = default)
    {
        _ = ct;
        var msg = await _main.PostGetPedidoTicket(new DtoGetPedidoTicket { iIdPedido = iIdPedido });
        Notificar(msg);
        return _main.LstDetalle.ToList();
    }

    /// <summary>Historial / promedio de cliente.</summary>
    public async Task<IList<DashboardDetalleRow>> GetClienteDetalleAsync(
        FiltroDashboardMock filtro, int iIdCliente, string agrupacion = "DIA", CancellationToken ct = default)
    {
        _ = ct;
        var msg = await _main.PostGetClienteDetalle(new DtoGetClienteDetalle
        {
            dtFechaInicio = filtro.dtFechaInicio.Date,
            dtFechaFin = filtro.dtFechaFin.Date,
            iIdCliente = iIdCliente,
            vchAgrupacion = string.IsNullOrWhiteSpace(agrupacion) ? "DIA" : agrupacion
        });
        Notificar(msg);
        return _main.LstDetalle.ToList();
    }

    /// <summary>Clientes/visitas asociados a un motivo sin venta.</summary>
    public async Task<IList<DashboardDetalleRow>> GetMotivoSinVentaDetalleAsync(
        FiltroDashboardMock filtro, string motivo, CancellationToken ct = default)
    {
        _ = ct;
        var msg = await _main.PostGetMotivoSinVentaDetalle(new DtoGetMotivoSinVentaDetalle
        {
            dtFechaInicio = filtro.dtFechaInicio.Date,
            dtFechaFin = filtro.dtFechaFin.Date,
            iIdRuta = filtro.iIdRuta,
            iIdVendedor = filtro.iIdVendedor,
            vchMotivo = motivo ?? string.Empty
        });
        Notificar(msg);
        return _main.LstDetalle.ToList();
    }

    /// <summary>
    /// Clave de orden para SERIE: iEntero (día ordinal o hora) o parseo de dd/MM[/yyyy] / HH:00.
    /// </summary>
    private static long OrdenCronologicoSerie(DashboardEstadoGeneralRow f)
    {
        if (f.iEntero > 0)
        {
            return f.iEntero;
        }

        var e = f.vchEtiqueta?.Trim() ?? string.Empty;
        if (e.Contains(':') && int.TryParse(e.Split(':')[0], out var hora))
        {
            return hora;
        }

        // dd/MM o dd/MM/yyyy → orden YYYYMMDD (año actual si no viene)
        var partes = e.Split('/');
        if (partes.Length >= 2
            && int.TryParse(partes[0], out var dia)
            && int.TryParse(partes[1], out var mes))
        {
            var anio = partes.Length >= 3 && int.TryParse(partes[2], out var a) && a > 0
                ? (a < 100 ? 2000 + a : a)
                : DateTime.Today.Year;
            // Si el mes es futuro lejano respecto a hoy (p. ej. dic con hoy ene), asumir año anterior
            if (mes > DateTime.Today.Month + 1 && anio == DateTime.Today.Year)
            {
                anio--;
            }

            return anio * 10000L + mes * 100L + dia;
        }

        return 0;
    }

    /// <summary>Formatea monto como moneda sin decimales (ej. $46,180).</summary>
    private static string Dinero(decimal valor) => "$" + valor.ToString("N0", Cultura);

    /// <summary>Convierte una fila KPI del SP en tarjeta de UI (monto / unidades / % según clave).</summary>
    private static KpiPulsoMock MapearKpi(DashboardEstadoGeneralRow f, string etiquetaVsAnterior)
    {
        var kpi = new KpiPulsoMock
        {
            vchTitulo = string.IsNullOrWhiteSpace(f.vchEtiqueta) ? f.vchClave : f.vchEtiqueta,
            vchSubtitulo = f.vchSubtitulo,
            dcVariacionPct = f.dcVariacionPct,
            bMostrarVariacion = false,
            vchEtiquetaContextual = string.Empty,
            vchClave = f.vchClave,
            vchAyuda = DashboardMetricHelp.ForKpi(f.vchClave)
        };

        switch (f.vchClave)
        {
            case "VENTA_NETA":
                kpi.vchValorPrincipal = Dinero(f.mValor);
                // Solo VENTA_NETA trae variación real del SP (vs periodo anterior de igual duración)
                kpi.bMostrarVariacion = true;
                kpi.vchEtiquetaContextual = etiquetaVsAnterior;
                kpi.vchAyuda =
                    "Venta neta del periodo filtrado. El % compara contra el periodo anterior de la misma duración (ej. si miras 30 días, contra los 30 días previos). " +
                    "Si el sync de salesOrder está atrasado, el periodo actual puede verse incompleto y el % salir muy negativo.";
                kpi.vchIcono = Icons.Material.Rounded.Payments;
                kpi.vchColorAccent = "#F27A1A";
                break;
            case "UNIDADES":
            case "LITROS": // compat si el SP viejo aún no se aplicó
                kpi.vchTitulo = "Unidades vendidas";
                kpi.vchValorPrincipal = f.dcValor.ToString("N0", Cultura);
                kpi.vchEtiquetaContextual = "piezas en PedidoDetalle (no litros)";
                kpi.vchIcono = Icons.Material.Rounded.Inventory2;
                kpi.vchColorAccent = "#0284C7";
                break;
            case "PEDIDOS":
                kpi.vchValorPrincipal = f.iEntero.ToString("N0", Cultura);
                kpi.vchEtiquetaContextual = "preventa + venta en ruta";
                kpi.vchIcono = Icons.Material.Rounded.ShoppingCart;
                kpi.vchColorAccent = "#5E9E28";
                break;
            case "CLIENTES":
                kpi.vchValorPrincipal = f.iEntero.ToString("N0", Cultura);
                kpi.vchEtiquetaContextual = "clientes distintos con compra";
                kpi.vchIcono = Icons.Material.Rounded.Groups;
                kpi.vchColorAccent = "#0F766E";
                break;
            case "VISITAS":
                kpi.vchValorPrincipal = f.iEntero.ToString("N0", Cultura);
                kpi.vchEtiquetaContextual = "visitas sincronizadas del periodo";
                kpi.vchIcono = Icons.Material.Rounded.PinDrop;
                kpi.vchColorAccent = "#D97706";
                break;
            case "EFECTIVIDAD":
                kpi.vchValorPrincipal = $"{f.dcValor.ToString("0", Cultura)}%";
                kpi.vchEtiquetaContextual = "visitas efectivas del periodo";
                kpi.vchIcono = Icons.Material.Rounded.WhereToVote;
                kpi.vchColorAccent = "#0F766E";
                break;
            case "TICKET":
                kpi.vchValorPrincipal = Dinero(f.mValor);
                kpi.vchEtiquetaContextual = $"{f.iEntero} pedidos con monto > 0";
                kpi.vchIcono = Icons.Material.Rounded.ReceiptLong;
                kpi.vchColorAccent = "#B47B00";
                break;
            case "META":
                kpi.vchValorPrincipal = $"{f.dcValor.ToString("0", Cultura)}%";
                // mValor = meta, mValorSecundario = venta neta acumulada
                kpi.vchSubtitulo = $"meta {Dinero(f.mValor)} · avance {Dinero(f.mValorSecundario)}";
                kpi.vchEtiquetaContextual = f.mValor == 0
                    ? "carga metas en MetaVenta para medir avance"
                    : "avance venta neta / meta";
                kpi.vchIcono = Icons.Material.Rounded.Flag;
                kpi.vchColorAccent = "#F27A1A";
                break;
            default:
                // KPI nuevo del SP aún sin formato dedicado: se muestra el valor monetario
                kpi.vchValorPrincipal = Dinero(f.mValor);
                kpi.vchIcono = Icons.Material.Rounded.Insights;
                kpi.vchColorAccent = "#F27A1A";
                break;
        }

        return kpi;
    }
}
