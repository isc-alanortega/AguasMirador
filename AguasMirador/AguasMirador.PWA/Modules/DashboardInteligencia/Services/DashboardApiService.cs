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
/// Mapea las filas tipadas de los SP (<c>vchTipoRegistro</c>) a los modelos de UI de los tabs 1-3.
/// Los tabs 4-5 siguen siendo mock: se delegan opcionalmente a <see cref="MockDashboardService"/>.
/// </summary>
public sealed class DashboardApiService
{
    private static readonly CultureInfo Cultura = CultureInfo.InvariantCulture;

    /// <summary>Orden y presentación de los KPI conocidos (clave SP → icono/color).</summary>
    private static readonly string[] OrdenKpi =
    [
        "VENTA_NETA", "LITROS", "COBRANZA", "DEVOLUCION", "MERMA", "EFECTIVIDAD", "TICKET", "FILL_RATE", "META"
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

    /// <summary>Crea el servicio con el Main de dashboard y, opcionalmente, el mock para tabs 4-5.</summary>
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
                dtUltimaGeneracion = DateTime.Now,
                vchComoEstuvoLaVenta = "El resumen con IA se activará en una fase posterior.",
                vchQueLlamoLaAtencion = "Revisa los KPI y las alertas abiertas de este periodo.",
                vchQueConvieneHacer = "Sincroniza Handy para tener datos al día."
            }
        };

        // Última sync UTC → hora local; 1900-01-01 significa "nunca"
        var sync = filas.Select(f => f.dtUltimaSyncUtc).DefaultIfEmpty(DateTime.MinValue).Max();
        if (sync.Year > 1900)
        {
            data.dtUltimaSyncHandy = DateTime.SpecifyKind(sync, DateTimeKind.Utc).ToLocalTime();
        }

        // KPIs en el orden definido; claves desconocidas se agregan al final
        var kpis = filas.Where(f => f.vchTipoRegistro == "KPI").ToList();
        foreach (var clave in OrdenKpi)
        {
            var fila = kpis.FirstOrDefault(k => k.vchClave == clave);
            if (fila != null)
            {
                data.Kpis.Add(MapearKpi(fila));
            }
        }

        foreach (var extra in kpis.Where(k => !OrdenKpi.Contains(k.vchClave)))
        {
            data.Kpis.Add(MapearKpi(extra));
        }

        // SERIE: venta (mValor), devolución (mValorSecundario) y merma (dcValor, solo granularidad hora)
        foreach (var s in filas.Where(f => f.vchTipoRegistro == "SERIE"))
        {
            data.SerieVentasDevoluciones.Add(new PuntoSerieTemporalMock
            {
                vchEtiqueta = s.vchEtiqueta,
                mVenta = s.mValor,
                mDevolucion = s.mValorSecundario,
                mMerma = s.dcValor,
                mPeriodoAnterior = 0
            });
        }

        // RUTA: venta (principal), merma (secundaria), vendedor en subtítulo
        foreach (var r in filas.Where(f => f.vchTipoRegistro == "RUTA"))
        {
            data.VentasPorRuta.Add(new BarraComparativaMock
            {
                vchEtiqueta = r.vchEtiqueta,
                mValorPrincipal = r.mValor,
                mValorSecundario = r.mValorSecundario,
                vchDetalle = string.IsNullOrWhiteSpace(r.vchSubtitulo)
                    ? $"merma {Dinero(r.mValorSecundario)}"
                    : $"{r.vchSubtitulo} · merma {Dinero(r.mValorSecundario)}"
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

    /// <summary>Tab 2 — consulta PostGetMetricasMercado (SABOR/GIRO); secciones IA quedan vacías.</summary>
    public async Task<AnalisisMercadoMock> GetAnalisisMercadoAsync(HorizonteMercado horizonte, bool regenerar, CancellationToken ct = default)
    {
        var hoy = DateTime.Today;
        // El horizonte define la ventana; "año anterior" compara los últimos 30 días de hace un año
        var (inicio, fin) = horizonte switch
        {
            HorizonteMercado.Ultimos90Dias => (hoy.AddDays(-89), hoy),
            HorizonteMercado.ComparativaAnioAnterior => (hoy.AddYears(-1).AddDays(-29), hoy.AddYears(-1)),
            _ => (hoy.AddDays(-29), hoy)
        };

        var msg = await _main.PostGetMetricasMercado(new DtoGetDashboardFiltro { dtFechaInicio = inicio, dtFechaFin = fin });
        Notificar(msg);

        var filas = _main.LstMetricasMercado;
        var data = new AnalisisMercadoMock
        {
            Horizonte = horizonte,
            dtUltimoEstudio = DateTime.Now
        };

        // Una fila por sabor: se agregan presentaciones y se recalculan porcentajes
        var sabores = filas
            .Where(f => f.vchTipoRegistro == "SABOR")
            .GroupBy(f => f.vchSabor)
            .Select(g =>
            {
                var venta = g.Sum(x => x.mVenta);
                var merma = g.Sum(x => x.mMerma);
                var devolucion = g.Sum(x => x.mDevolucion);
                var pctMerma = venta == 0 ? 0 : merma / venta * 100m;
                var pctDevolucion = venta == 0 ? 0 : devolucion / venta * 100m;
                return new SaborRentabilidadMock
                {
                    vchSabor = g.Key,
                    dcLitrosVendidos = g.Sum(x => x.dcLitros),
                    dcPctMerma = Math.Round(pctMerma, 1),
                    dcPctDevolucion = Math.Round(pctDevolucion, 1),
                    // Misma regla que el SP por fila: merma alta = baja, merma mínima con venta = sube
                    vchTendencia = pctMerma > 5m ? "Bajando" : (venta > 0 && pctMerma < 2m ? "Subiendo" : "Estable")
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

        var data = new DesempenoEquipoMock
        {
            TablaDesempeno = tabla,
            CoachingIa = new ResumenIaMock
            {
                vchTituloRango = focoIndividual
                    ? $"Coaching · {lider!.vchVendedor} · {filtro.vchEtiquetaPeriodo}"
                    : $"Diagnóstico de equipo · {filtro.vchEtiquetaPeriodo}",
                dtUltimaGeneracion = DateTime.Now,
                vchComoEstuvoLaVenta = "El coaching con IA se activará en una fase posterior.",
                vchQueLlamoLaAtencion = "Revisa el ranking y el semáforo por vendedor.",
                vchQueConvieneHacer = "Usa la tabla de desempeño para priorizar acompañamientos."
            }
        };

        data.KpisEquipo.Add(new KpiPulsoMock
        {
            vchTitulo = focoIndividual ? "Venta del vendedor" : "Líder del periodo",
            vchValorPrincipal = lider is null ? "—" : Dinero(lider.mVenta),
            vchSubtitulo = lider is null ? "Sin datos" : $"{lider.vchVendedor} · meta {lider.dcPctAvanceMeta:0}%",
            dcVariacionPct = lider is null ? 0 : lider.dcPctAvanceMeta - 100m,
            vchEtiquetaContextual = "vs. meta prorrateada",
            vchIcono = Icons.Material.Rounded.EmojiEvents,
            vchColorAccent = "#F27A1A"
        });
        data.KpisEquipo.Add(new KpiPulsoMock
        {
            vchTitulo = "Efectividad promedio",
            vchValorPrincipal = tabla.Count == 0 ? "—" : $"{tabla.Average(x => x.dcEfectividadPct):0}%",
            vchSubtitulo = "visitas efectivas / totales",
            vchEtiquetaContextual = "resultado efectivo Handy",
            vchIcono = Icons.Material.Rounded.Insights,
            vchColorAccent = "#0284C7"
        });
        data.KpisEquipo.Add(new KpiPulsoMock
        {
            vchTitulo = "Cumplimiento visitas",
            vchValorPrincipal = tabla.Count == 0
                ? "—"
                : $"{tabla.Sum(x => x.iClientesVisitados)} / {tabla.Sum(x => x.iClientesAsignados)}",
            vchSubtitulo = "visitados vs. programados",
            vchEtiquetaContextual = "calendarEvent Handy",
            vchIcono = Icons.Material.Rounded.Map,
            vchColorAccent = "#5E9E28"
        });
        data.KpisEquipo.Add(new KpiPulsoMock
        {
            vchTitulo = "Km / merma alerta",
            vchValorPrincipal = tabla.Count == 0 ? "—" : $"{tabla.Sum(x => x.dcKmRecorridos):0} km",
            vchSubtitulo = tabla.Count == 0
                ? "Sin datos"
                : $"Merma máx {tabla.Max(x => x.dcPctMerma):0.0}% · {tabla.OrderByDescending(x => x.dcPctMerma).First().vchRuta}",
            vchEtiquetaContextual = "distanceTravelled + ullage",
            vchIcono = Icons.Material.Rounded.WarningAmber,
            vchColorAccent = "#C23B4A"
        });

        foreach (var x in tabla)
        {
            data.VentaVsMermaPorRuta.Add(new BarraComparativaMock
            {
                vchEtiqueta = string.IsNullOrWhiteSpace(x.vchRuta) ? x.vchVendedor : x.vchRuta,
                mValorPrincipal = x.mVenta,
                mValorSecundario = x.mMerma,
                vchDetalle = $"{x.vchVendedor} · meta {x.dcPctAvanceMeta:0}%"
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
    // Tabs 4-5 — mock opcional
    // ---------------------------------------------------------------------

    /// <summary>Tab 4 — delega al mock si existe; si no, devuelve un shell vacío.</summary>
    public Task<ClientesCrecimientoMock> GetClientesCrecimientoAsync(FiltroDashboardMock filtro, CancellationToken ct = default) =>
        _mock is null ? Task.FromResult(new ClientesCrecimientoMock()) : _mock.GetClientesCrecimientoAsync(filtro, ct);

    /// <summary>Tab 5 — delega al mock si existe; si no, devuelve un shell vacío.</summary>
    public Task<BitacoraIaRecordsMock> GetBitacoraIaAsync(CancellationToken ct = default) =>
        _mock is null ? Task.FromResult(new BitacoraIaRecordsMock()) : _mock.GetBitacoraIaAsync(ct);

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

    /// <summary>Formatea monto como moneda sin decimales (ej. $46,180).</summary>
    private static string Dinero(decimal valor) => "$" + valor.ToString("N0", Cultura);

    /// <summary>Convierte una fila KPI del SP en tarjeta de UI (monto vs. porcentaje vs. litros según clave).</summary>
    private static KpiPulsoMock MapearKpi(DashboardEstadoGeneralRow f)
    {
        var kpi = new KpiPulsoMock
        {
            vchTitulo = string.IsNullOrWhiteSpace(f.vchEtiqueta) ? f.vchClave : f.vchEtiqueta,
            vchSubtitulo = f.vchSubtitulo,
            dcVariacionPct = f.dcVariacionPct,
            vchEtiquetaContextual = string.Empty
        };

        switch (f.vchClave)
        {
            case "VENTA_NETA":
                kpi.vchValorPrincipal = Dinero(f.mValor);
                kpi.vchEtiquetaContextual = "vs. periodo comparable";
                kpi.vchIcono = Icons.Material.Rounded.Payments;
                kpi.vchColorAccent = "#F27A1A";
                break;
            case "LITROS":
                kpi.vchValorPrincipal = $"{f.dcValor.ToString("N0", Cultura)} L";
                kpi.vchEtiquetaContextual = "volumen operativo";
                kpi.vchIcono = Icons.Material.Rounded.WaterDrop;
                kpi.vchColorAccent = "#0284C7";
                break;
            case "COBRANZA":
                kpi.vchValorPrincipal = Dinero(f.mValor);
                kpi.vchEtiquetaContextual = $"Recup. {f.dcValor.ToString("0", Cultura)}% de venta neta";
                kpi.vchIcono = Icons.Material.Rounded.AccountBalanceWallet;
                kpi.vchColorAccent = "#5E9E28";
                break;
            case "DEVOLUCION":
                kpi.vchValorPrincipal = $"{Dinero(f.mValor)} ({f.dcValor.ToString("0.0", Cultura)}%)";
                kpi.vchEtiquetaContextual = "separado de merma";
                kpi.vchIcono = Icons.Material.Rounded.Undo;
                kpi.vchColorAccent = "#D97706";
                break;
            case "MERMA":
                kpi.vchValorPrincipal = $"{Dinero(f.mValor)} ({f.dcValor.ToString("0.0", Cultura)}%)";
                kpi.vchEtiquetaContextual = "meta ≤ 3.5%";
                kpi.vchIcono = Icons.Material.Rounded.Recycling;
                kpi.vchColorAccent = "#C23B4A";
                break;
            case "EFECTIVIDAD":
                kpi.vchValorPrincipal = $"{f.dcValor.ToString("0", Cultura)}%";
                kpi.vchEtiquetaContextual = "resultado efectivo Handy";
                kpi.vchIcono = Icons.Material.Rounded.WhereToVote;
                kpi.vchColorAccent = "#0F766E";
                break;
            case "TICKET":
                kpi.vchValorPrincipal = Dinero(f.mValor);
                kpi.vchEtiquetaContextual = $"{f.iEntero} pedidos efectivos";
                kpi.vchIcono = Icons.Material.Rounded.ReceiptLong;
                kpi.vchColorAccent = "#B47B00";
                break;
            case "FILL_RATE":
                kpi.vchValorPrincipal = $"{f.dcValor.ToString("0", Cultura)}%";
                kpi.vchEtiquetaContextual = "preventa";
                kpi.vchIcono = Icons.Material.Rounded.LocalShipping;
                kpi.vchColorAccent = "#0284C7";
                break;
            case "META":
                kpi.vchValorPrincipal = $"{f.dcValor.ToString("0", Cultura)}%";
                // mValor = meta, mValorSecundario = venta neta acumulada
                kpi.vchSubtitulo = $"meta {Dinero(f.mValor)} · avance {Dinero(f.mValorSecundario)}";
                kpi.vchEtiquetaContextual = "prorrateo pendiente";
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
