namespace AguasMirador.PWA.Modules.DashboardInteligencia.Models;

/// <summary>
/// Rangos rápidos del selector de periodo del dashboard ejecutivo.
/// </summary>
public enum TipoPeriodoDashboard
{
    Hoy = 0,
    EstaSemana = 1,
    EsteMes = 2,
    Personalizado = 3
}

/// <summary>
/// Criterio de ordenamiento del ranking de vendedores/rutas (Tab 3).
/// </summary>
public enum CriterioRankingDesempeno
{
    MayorVenta = 0,
    MayorEfectividad = 1,
    MenorMerma = 2,
    MayorCobranza = 3
}

/// <summary>
/// Horizonte de análisis interno para el estudio de mercado (Tab 2).
/// </summary>
public enum HorizonteMercado
{
    Ultimos30Dias = 0,
    Ultimos90Dias = 1,
    ComparativaAnioAnterior = 2
}

/// <summary>
/// Filtros globales compartidos por los tabs del módulo.
/// </summary>
public sealed class FiltroDashboardMock
{
    /// <summary>Periodo rápido seleccionado.</summary>
    public TipoPeriodoDashboard TipoPeriodo { get; set; } = TipoPeriodoDashboard.Hoy;

    /// <summary>Inicio del rango efectivo (inclusive).</summary>
    public DateTime dtFechaInicio { get; set; } = DateTime.Today;

    /// <summary>Fin del rango efectivo (inclusive).</summary>
    public DateTime dtFechaFin { get; set; } = DateTime.Today;

    /// <summary>Id de ruta; 0 = Todas.</summary>
    public int iIdRuta { get; set; }

    /// <summary>Id de vendedor; 0 = Todos.</summary>
    public int iIdVendedor { get; set; }

    /// <summary>Texto visible del periodo para encabezados de IA.</summary>
    public string vchEtiquetaPeriodo { get; set; } = "Hoy";
}

/// <summary>
/// Opción compacta para combos de ruta/vendedor.
/// </summary>
public sealed class OpcionFiltroMock
{
    public int iId { get; set; }
    public string vchNombre { get; set; } = string.Empty;
}

/// <summary>
/// Tarjeta KPI de pulso inmediato.
/// </summary>
public sealed class KpiPulsoMock
{
    public string vchTitulo { get; set; } = string.Empty;
    public string vchValorPrincipal { get; set; } = string.Empty;
    public string vchSubtitulo { get; set; } = string.Empty;
    public decimal dcVariacionPct { get; set; }
    public string vchEtiquetaContextual { get; set; } = string.Empty;
    public string vchIcono { get; set; } = string.Empty;
    public string vchColorAccent { get; set; } = "#A50A3A";
}

/// <summary>
/// Punto de serie temporal (hora o día) para gráficas.
/// </summary>
public sealed class PuntoSerieTemporalMock
{
    public string vchEtiqueta { get; set; } = string.Empty;
    public decimal mVenta { get; set; }
    public decimal mDevolucion { get; set; }
    public decimal mPeriodoAnterior { get; set; }
    public int iTotalPedidos { get; set; }
}

/// <summary>
/// Barra horizontal por ruta/vendedor o motivo.
/// </summary>
public sealed class BarraComparativaMock
{
    public string vchEtiqueta { get; set; } = string.Empty;
    public decimal mValorPrincipal { get; set; }
    public decimal mValorSecundario { get; set; }
    public string vchDetalle { get; set; } = string.Empty;
}

/// <summary>
/// Narrativa ejecutiva generada por IA (mock).
/// </summary>
public sealed class ResumenIaMock
{
    public string vchTituloRango { get; set; } = string.Empty;
    public DateTime dtUltimaGeneracion { get; set; }
    public string vchComoEstuvoLaVenta { get; set; } = string.Empty;
    public string vchQueLlamoLaAtencion { get; set; } = string.Empty;
    public string vchQueConvieneHacer { get; set; } = string.Empty;
}

/// <summary>
/// Alerta operativa del radar rápido.
/// </summary>
public sealed class AlertaOperativaMock
{
    public string vchSeveridad { get; set; } = "Info";
    public string vchCategoria { get; set; } = string.Empty;
    public string vchDescripcion { get; set; } = string.Empty;
    public string vchAccion { get; set; } = "Ver detalle";
}

/// <summary>
/// Payload completo del Tab 1 — Estado General.
/// </summary>
public sealed class EstadoGeneralMock
{
    public IList<KpiPulsoMock> Kpis { get; set; } = new List<KpiPulsoMock>();
    public IList<PuntoSerieTemporalMock> SerieVentasDevoluciones { get; set; } = new List<PuntoSerieTemporalMock>();
    public IList<BarraComparativaMock> VentasPorRuta { get; set; } = new List<BarraComparativaMock>();
    public ResumenIaMock ResumenIa { get; set; } = new();
    public IList<AlertaOperativaMock> Alertas { get; set; } = new List<AlertaOperativaMock>();
    public bool bGranularidadPorHora { get; set; }
}

/// <summary>
/// Tarjeta de oportunidad de temporada / clima / insumos (Tab 2).
/// </summary>
public sealed class OportunidadMercadoMock
{
    public string vchTitulo { get; set; } = string.Empty;
    public string vchCuerpo { get; set; } = string.Empty;
    public string vchIcono { get; set; } = string.Empty;
    public string vchEtiqueta { get; set; } = string.Empty;
}

/// <summary>
/// Comparativa de sabor: litros, merma y tendencia.
/// </summary>
public sealed class SaborRentabilidadMock
{
    public string vchSabor { get; set; } = string.Empty;
    public decimal dcLitrosVendidos { get; set; }
    public decimal dcPctMerma { get; set; }
    public string vchTendencia { get; set; } = "Estable";
}

/// <summary>
/// Diagnóstico cruzado accionable (Tab 2).
/// </summary>
public sealed class DiagnosticoCruzadoMock
{
    public string vchCaso { get; set; } = string.Empty;
    public string vchTitulo { get; set; } = string.Empty;
    public string vchRecomendacion { get; set; } = string.Empty;
    public string vchSeveridad { get; set; } = "Info";
}

/// <summary>
/// Acción comercial sugerida lista para bajar a ruta.
/// </summary>
public sealed class AccionComercialMock
{
    public string vchMeta { get; set; } = string.Empty;
    public string vchProducto { get; set; } = string.Empty;
    public string vchSegmento { get; set; } = string.Empty;
    public string vchMensajePromo { get; set; } = string.Empty;
}

/// <summary>
/// Payload completo del Tab 2 — Análisis de Mercado.
/// </summary>
public sealed class AnalisisMercadoMock
{
    public DateTime dtUltimoEstudio { get; set; }
    public HorizonteMercado Horizonte { get; set; } = HorizonteMercado.Ultimos30Dias;
    public IList<OportunidadMercadoMock> Oportunidades { get; set; } = new List<OportunidadMercadoMock>();
    public IList<SaborRentabilidadMock> Sabores { get; set; } = new List<SaborRentabilidadMock>();
    public IList<DiagnosticoCruzadoMock> Diagnosticos { get; set; } = new List<DiagnosticoCruzadoMock>();
    public IList<string> TendenciasPresentacion { get; set; } = new List<string>();
    public IList<string> EstrategiasCompetencia { get; set; } = new List<string>();
    public IList<AccionComercialMock> PlanAccion { get; set; } = new List<AccionComercialMock>();
}

/// <summary>
/// Fila de desempeño por vendedor/ruta (Tab 3).
/// </summary>
public sealed class DesempenoVendedorMock
{
    public int iIdVendedor { get; set; }
    public string vchVendedor { get; set; } = string.Empty;
    public string vchRuta { get; set; } = string.Empty;
    public int iClientesVisitados { get; set; }
    public int iClientesAsignados { get; set; }
    public int iPedidos { get; set; }
    public decimal mVenta { get; set; }
    public decimal dcPctAvanceMeta { get; set; }
    public decimal dcEfectividadPct { get; set; }
    public decimal mTicketPromedio { get; set; }
    public decimal mMerma { get; set; }
    public decimal dcPctMerma { get; set; }
    public decimal mCobranza { get; set; }
    public int iMinutosVisitaPromedio { get; set; }
    public decimal dcPctGeocercaOk { get; set; }
    public string vchSemaforo { get; set; } = "En ritmo";
}

/// <summary>
/// Payload completo del Tab 3 — Desempeño de Vendedores y Rutas.
/// </summary>
public sealed class DesempenoEquipoMock
{
    public IList<KpiPulsoMock> KpisEquipo { get; set; } = new List<KpiPulsoMock>();
    public IList<BarraComparativaMock> VentaVsMermaPorRuta { get; set; } = new List<BarraComparativaMock>();
    public IList<BarraComparativaMock> MotivosSinVenta { get; set; } = new List<BarraComparativaMock>();
    public IList<DesempenoVendedorMock> TablaDesempeno { get; set; } = new List<DesempenoVendedorMock>();
    public ResumenIaMock CoachingIa { get; set; } = new();
}
