namespace AguasMirador.PWA.Modules.DashboardInteligencia.Models;

/// <summary>Rangos rápidos del selector de periodo del dashboard ejecutivo.</summary>
public enum TipoPeriodoDashboard
{
    Hoy = 0,
    EstaSemana = 1,
    EsteMes = 2,
    Personalizado = 3,
    /// <summary>Últimos 30 días hasta hoy (útil cuando la sync de pedidos no llega al día actual).</summary>
    Ultimos30Dias = 4
}

/// <summary>Criterio de ordenamiento del ranking de vendedores/rutas (Tab 3).</summary>
public enum CriterioRankingDesempeno
{
    MayorVenta = 0,
    MayorEfectividad = 1,
    MenorMerma = 2,
    MayorCobranza = 3
}

/// <summary>Horizonte de análisis interno para el estudio de mercado (Tab 2).</summary>
public enum HorizonteMercado
{
    Ultimos30Dias = 0,
    Ultimos90Dias = 1,
    ComparativaAnioAnterior = 2
}

/// <summary>Estado de una alerta operativa.</summary>
public enum EstadoAlertaMock
{
    Abierta = 0,
    Atendida = 1,
    Descartada = 2
}

/// <summary>Estado de una recomendación IA.</summary>
public enum EstadoRecomendacionMock
{
    Pendiente = 0,
    Aprobada = 1,
    Descartada = 2,
    Ejecutada = 3
}

/// <summary>Filtros globales compartidos por los tabs del módulo.</summary>
public sealed class FiltroDashboardMock
{
    public TipoPeriodoDashboard TipoPeriodo { get; set; } = TipoPeriodoDashboard.Hoy;
    public DateTime dtFechaInicio { get; set; } = DateTime.Today;
    public DateTime dtFechaFin { get; set; } = DateTime.Today;
    public int iIdRuta { get; set; }
    public int iIdVendedor { get; set; }
    public string vchEtiquetaPeriodo { get; set; } = "Hoy";
}

/// <summary>Opción compacta para combos de ruta/vendedor.</summary>
public sealed class OpcionFiltroMock
{
    public int iId { get; set; }
    public string vchNombre { get; set; } = string.Empty;
}

/// <summary>Tarjeta KPI de pulso inmediato.</summary>
public sealed class KpiPulsoMock
{
    public string vchTitulo { get; set; } = string.Empty;
    public string vchValorPrincipal { get; set; } = string.Empty;
    public string vchSubtitulo { get; set; } = string.Empty;
    public decimal dcVariacionPct { get; set; }
    /// <summary>
    /// Si es false, no se muestra el chip ±%. Evita +0.0% engañoso cuando no hay comparación.
    /// </summary>
    public bool bMostrarVariacion { get; set; }
    public string vchEtiquetaContextual { get; set; } = string.Empty;
    public string vchIcono { get; set; } = string.Empty;
    public string vchColorAccent { get; set; } = "#F27A1A";
    /// <summary>Clave SP (VENTA_NETA, UNIDADES, PEDIDOS…) para el texto del botón (i).</summary>
    public string vchClave { get; set; } = string.Empty;
    /// <summary>Explicación al cliente vía botón (i).</summary>
    public string vchAyuda { get; set; } = string.Empty;
}

/// <summary>Punto de serie temporal (hora o día) para gráficas.</summary>
public sealed class PuntoSerieTemporalMock
{
    public string vchEtiqueta { get; set; } = string.Empty;
    public decimal mVenta { get; set; }
    public decimal mDevolucion { get; set; }
    public decimal mMerma { get; set; }
    public decimal mPeriodoAnterior { get; set; }
    public int iTotalPedidos { get; set; }
}

/// <summary>Barra horizontal por ruta/vendedor o motivo.</summary>
public sealed class BarraComparativaMock
{
    public string vchEtiqueta { get; set; } = string.Empty;
    public decimal mValorPrincipal { get; set; }
    public decimal mValorSecundario { get; set; }
    public string vchDetalle { get; set; } = string.Empty;
}

/// <summary>Narrativa ejecutiva generada por IA (mock).</summary>
public sealed class ResumenIaMock
{
    public string vchTituloRango { get; set; } = string.Empty;
    public DateTime dtUltimaGeneracion { get; set; }
    public string vchComoEstuvoLaVenta { get; set; } = string.Empty;
    public string vchQueLlamoLaAtencion { get; set; } = string.Empty;
    public string vchQueConvieneHacer { get; set; } = string.Empty;
}

/// <summary>Alerta operativa del radar rápido.</summary>
public sealed class AlertaOperativaMock
{
    public int iIdAlerta { get; set; }
    public string vchSeveridad { get; set; } = "Info";
    public string vchCategoria { get; set; } = string.Empty;
    public string vchDescripcion { get; set; } = string.Empty;
    public string vchAccion { get; set; } = "Ver detalle";
    public EstadoAlertaMock Estado { get; set; } = EstadoAlertaMock.Abierta;
}

/// <summary>Payload completo del Tab 1 — Estado General.</summary>
public sealed class EstadoGeneralMock
{
    public DateTime dtUltimaSyncHandy { get; set; }
    public IList<KpiPulsoMock> Kpis { get; set; } = new List<KpiPulsoMock>();
    public IList<PuntoSerieTemporalMock> SerieVentasDevoluciones { get; set; } = new List<PuntoSerieTemporalMock>();
    public IList<BarraComparativaMock> VentasPorRuta { get; set; } = new List<BarraComparativaMock>();
    public ResumenIaMock ResumenIa { get; set; } = new();
    public IList<AlertaOperativaMock> Alertas { get; set; } = new List<AlertaOperativaMock>();
    public bool bGranularidadPorHora { get; set; }
}

/// <summary>Tarjeta de oportunidad de temporada / clima / insumos (Tab 2).</summary>
public sealed class OportunidadMercadoMock
{
    public string vchTitulo { get; set; } = string.Empty;
    public string vchCuerpo { get; set; } = string.Empty;
    public string vchIcono { get; set; } = string.Empty;
    public string vchEtiqueta { get; set; } = string.Empty;
}

/// <summary>Comparativa de sabor+presentación: unidades vendidas (dcLitrosVendidos = piezas), merma y tendencia.</summary>
public sealed class SaborRentabilidadMock
{
    public string vchSabor { get; set; } = string.Empty;
    public string vchPresentacion { get; set; } = string.Empty;
    public decimal dcLitrosVendidos { get; set; }
    public decimal mVenta { get; set; }
    public decimal dcPctParticipacion { get; set; }
    public decimal dcPctMerma { get; set; }
    public decimal dcPctDevolucion { get; set; }
    public string vchTendencia { get; set; } = "Estable";
}

/// <summary>Diagnóstico cruzado accionable (Tab 2).</summary>
public sealed class DiagnosticoCruzadoMock
{
    public string vchCaso { get; set; } = string.Empty;
    public string vchTitulo { get; set; } = string.Empty;
    public string vchRecomendacion { get; set; } = string.Empty;
    public string vchSeveridad { get; set; } = "Info";
}

/// <summary>Acción comercial sugerida lista para bajar a ruta.</summary>
public sealed class AccionComercialMock
{
    public int iIdRecomendacion { get; set; }
    public string vchMeta { get; set; } = string.Empty;
    public string vchProducto { get; set; } = string.Empty;
    public string vchSegmento { get; set; } = string.Empty;
    public string vchMensajePromo { get; set; } = string.Empty;
    public EstadoRecomendacionMock Estado { get; set; } = EstadoRecomendacionMock.Pendiente;
}

/// <summary>Pronóstico de demanda a 7 días por sabor.</summary>
public sealed class PronosticoDemandaMock
{
    public string vchSabor { get; set; } = string.Empty;
    public decimal dcLitrosPronosticados { get; set; }
    public decimal dcLitrosSugeridosProduccion { get; set; }
    public string vchMotivo { get; set; } = string.Empty;
}

/// <summary>Punto de precio de insumo agrícola.</summary>
public sealed class PrecioInsumoMock
{
    public string vchInsumo { get; set; } = string.Empty;
    public string vchEtiquetaFecha { get; set; } = string.Empty;
    public decimal mPrecio { get; set; }
}

/// <summary>Historial de un estudio de mercado generado.</summary>
public sealed class EstudioMercadoHistorialMock
{
    public DateTime dtGenerado { get; set; }
    public string vchHorizonte { get; set; } = string.Empty;
    public string vchResumen { get; set; } = string.Empty;
    public IList<string> Fuentes { get; set; } = new List<string>();
}

/// <summary>Payload completo del Tab 2 — Análisis de Mercado.</summary>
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
    public IList<PronosticoDemandaMock> Pronostico7Dias { get; set; } = new List<PronosticoDemandaMock>();
    public IList<PrecioInsumoMock> PreciosInsumo { get; set; } = new List<PrecioInsumoMock>();
    public IList<EstudioMercadoHistorialMock> HistorialEstudios { get; set; } = new List<EstudioMercadoHistorialMock>();
}

/// <summary>Cliente top o en riesgo de un vendedor.</summary>
public sealed class ClienteVendedorMock
{
    public string vchCliente { get; set; } = string.Empty;
    public string vchSegmento { get; set; } = string.Empty;
    public decimal mVenta { get; set; }
    public int iDiasSinCompra { get; set; }
    public string vchEstado { get; set; } = "Activo";
}

/// <summary>Fila de desempeño por vendedor/ruta (Tab 3).</summary>
public sealed class DesempenoVendedorMock
{
    public int iIdVendedor { get; set; }
    public int iIdRuta { get; set; }
    public string vchVendedor { get; set; } = string.Empty;
    public string vchRuta { get; set; } = string.Empty;
    public int iClientesVisitados { get; set; }
    public int iClientesAsignados { get; set; }
    public int iPedidos { get; set; }
    public decimal mVenta { get; set; }
    public decimal mMeta { get; set; }
    public decimal dcPctAvanceMeta { get; set; }
    public decimal dcEfectividadPct { get; set; }
    public decimal mTicketPromedio { get; set; }
    public decimal mMerma { get; set; }
    public decimal dcPctMerma { get; set; }
    public decimal mDevolucion { get; set; }
    public decimal mCobranza { get; set; }
    public int iMinutosVisitaPromedio { get; set; }
    public decimal dcPctGeocercaOk { get; set; }
    public decimal dcKmRecorridos { get; set; }
    public string vchSemaforo { get; set; } = "En ritmo";
}

/// <summary>Payload completo del Tab 3 — Desempeño de Vendedores y Rutas.</summary>
public sealed class DesempenoEquipoMock
{
    public IList<KpiPulsoMock> KpisEquipo { get; set; } = new List<KpiPulsoMock>();
    public IList<BarraComparativaMock> VentaVsMermaPorRuta { get; set; } = new List<BarraComparativaMock>();
    public IList<BarraComparativaMock> MotivosSinVenta { get; set; } = new List<BarraComparativaMock>();
    public IList<DesempenoVendedorMock> TablaDesempeno { get; set; } = new List<DesempenoVendedorMock>();
    public ResumenIaMock CoachingIa { get; set; } = new();
    public IList<ClienteVendedorMock> ClientesTop { get; set; } = new List<ClienteVendedorMock>();
    public IList<ClienteVendedorMock> ClientesDejaronDeComprar { get; set; } = new List<ClienteVendedorMock>();
}

/// <summary>Fila de cliente en riesgo / pareto (Tab 4).</summary>
public sealed class ClienteCrecimientoMock
{
    public int iIdCliente { get; set; }
    public string vchCliente { get; set; } = string.Empty;
    public string vchSegmento { get; set; } = string.Empty;
    public string vchZona { get; set; } = string.Empty;
    public string vchVendedor { get; set; } = string.Empty;
    public decimal mVentaPeriodo { get; set; }
    public decimal dcPctParticipacion { get; set; }
    public int iDiasSinCompra { get; set; }
    public string vchEstado { get; set; } = "Activo";
}

/// <summary>Cohorte de retención por mes de alta.</summary>
public sealed class CohorteRetencionMock
{
    public string vchMesAlta { get; set; } = string.Empty;
    public int iClientes { get; set; }
    public decimal dcPctActivosMes1 { get; set; }
    public decimal dcPctActivosMes3 { get; set; }
    public decimal dcPctActivosMes6 { get; set; }
}

/// <summary>Payload Tab 4 — Clientes y Crecimiento.</summary>
public sealed class ClientesCrecimientoMock
{
    public IList<KpiPulsoMock> Kpis { get; set; } = new List<KpiPulsoMock>();
    public IList<ClienteCrecimientoMock> ParetoTop20 { get; set; } = new List<ClienteCrecimientoMock>();
    /// <summary>Total de clientes con venta en el periodo (para paginar Pareto de 20 en 20).</summary>
    public int iTotalPareto { get; set; }
    public IList<BarraComparativaMock> VentaPorSegmento { get; set; } = new List<BarraComparativaMock>();
    public IList<BarraComparativaMock> VentaPorZona { get; set; } = new List<BarraComparativaMock>();
    public IList<ClienteCrecimientoMock> ClientesEnRiesgo { get; set; } = new List<ClienteCrecimientoMock>();
    public IList<CohorteRetencionMock> Cohortes { get; set; } = new List<CohorteRetencionMock>();
}

/// <summary>Registro de análisis IA en bitácora (Tab 5).</summary>
public sealed class AnalisisIaBitacoraMock
{
    public int iIdAnalisis { get; set; }
    public DateTime dtGenerado { get; set; }
    public string vchTipo { get; set; } = string.Empty;
    public string vchAlcance { get; set; } = string.Empty;
    public string vchModelo { get; set; } = string.Empty;
    public decimal mCostoEstimado { get; set; }
    public string vchResumen { get; set; } = string.Empty;
    public bool? bUtil { get; set; }
}

/// <summary>Recomendación con seguimiento de impacto (Tab 5).</summary>
public sealed class RecomendacionImpactoMock
{
    public int iIdRecomendacion { get; set; }
    public string vchAccion { get; set; } = string.Empty;
    public string vchProducto { get; set; } = string.Empty;
    public EstadoRecomendacionMock Estado { get; set; }
    public decimal? dcImpactoPct { get; set; }
    public string vchMetrica { get; set; } = string.Empty;
}

/// <summary>Récord histórico del negocio.</summary>
public sealed class RecordNegocioMock
{
    public string vchTitulo { get; set; } = string.Empty;
    public string vchValor { get; set; } = string.Empty;
    public string vchDetalle { get; set; } = string.Empty;
    public DateTime dtFecha { get; set; }
    public string vchIcono { get; set; } = string.Empty;
}

/// <summary>Payload Tab 5 — Bitácora IA y Récords.</summary>
public sealed class BitacoraIaRecordsMock
{
    public IList<AnalisisIaBitacoraMock> Analisis { get; set; } = new List<AnalisisIaBitacoraMock>();
    public IList<RecomendacionImpactoMock> Recomendaciones { get; set; } = new List<RecomendacionImpactoMock>();
    public IList<RecordNegocioMock> Records { get; set; } = new List<RecordNegocioMock>();
    public decimal mCostoIaAcumuladoMes { get; set; }
}
