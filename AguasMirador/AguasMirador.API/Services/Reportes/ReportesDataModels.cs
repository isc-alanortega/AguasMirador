using AguasMirador.Share.Objects.Clientes;
using AguasMirador.Share.Objects.DashboardInteligencia;
using AguasMirador.Share.Objects.DistribuidoresRutas;

namespace AguasMirador.API.Services.Reportes
{
	/// <summary>
	/// Datos consolidados para el Reporte Individual de Expediente de Cliente (PDF / Excel).
	/// </summary>
	public sealed class ClienteExpedienteReporteData
	{
		public string EtiquetaPeriodo { get; init; } = string.Empty;
		public DateTime FechaInicio { get; init; }
		public DateTime FechaFin { get; init; }
		public ClienteExpedienteRow Ficha { get; init; } = new();
		public IReadOnlyList<ClienteExpedienteRow> DiasSemana { get; init; } = Array.Empty<ClienteExpedienteRow>();
		public IReadOnlyList<ClienteExpedienteRow> MotivosVisita { get; init; } = Array.Empty<ClienteExpedienteRow>();
		public ClienteEvolucionRow? KpiEvolucion { get; init; }
		public IReadOnlyList<ClienteEvolucionRow> SerieEvolucion { get; init; } = Array.Empty<ClienteEvolucionRow>();
		public IReadOnlyList<ClienteEvolucionRow> CambiosProductos { get; init; } = Array.Empty<ClienteEvolucionRow>();
		public IReadOnlyList<ClienteHistorialRow> RankingSabores { get; init; } = Array.Empty<ClienteHistorialRow>();
		public IReadOnlyList<ClienteHistorialRow> HistorialPedidos { get; init; } = Array.Empty<ClienteHistorialRow>();
		public IReadOnlyList<ClienteHistorialRow> VisitasSinVenta { get; init; } = Array.Empty<ClienteHistorialRow>();
	}

	/// <summary>
	/// Datos consolidados para el Reporte General de Cartera / Galería de Clientes (PDF / Excel).
	/// </summary>
	public sealed class ClientesGaleriaReporteData
	{
		public string EtiquetaPeriodo { get; init; } = string.Empty;
		public DateTime FechaInicio { get; init; }
		public DateTime FechaFin { get; init; }
		public string ResumenFiltros { get; init; } = "Cartera completa";
		public ClienteGaleriaRow Resumen { get; init; } = new();
		public IReadOnlyList<ClienteGaleriaRow> Clientes { get; init; } = Array.Empty<ClienteGaleriaRow>();
	}

	/// <summary>
	/// Datos consolidados para el Reporte Individual de Distribuidor y Hoja de Ruta #1..#N (PDF / Excel).
	/// </summary>
	public sealed class DistribuidorDetalleReporteData
	{
		public string EtiquetaPeriodo { get; init; } = string.Empty;
		public DateTime FechaInicio { get; init; }
		public DateTime FechaFin { get; init; }
		public string EtiquetaRutaActiva { get; init; } = string.Empty;
		public DistribuidorPerfilRow Perfil { get; init; } = new();
		public IReadOnlyList<DistribuidorPerfilRow> Sabores { get; init; } = Array.Empty<DistribuidorPerfilRow>();
		public IReadOnlyList<DistribuidorPerfilRow> RutasHabituales { get; init; } = Array.Empty<DistribuidorPerfilRow>();
		public IReadOnlyList<DistribuidorParadaRow> Itinerario { get; init; } = Array.Empty<DistribuidorParadaRow>();
		public IReadOnlyList<DistribuidorCarteraRow> Cartera { get; init; } = Array.Empty<DistribuidorCarteraRow>();
	}

	/// <summary>
	/// Datos consolidados para el Reporte Comparativo de Distribuidores y Rutas (PDF / Excel).
	/// </summary>
	public sealed class DistribuidoresResumenReporteData
	{
		public string EtiquetaPeriodo { get; init; } = string.Empty;
		public DateTime FechaInicio { get; init; }
		public DateTime FechaFin { get; init; }
		public IReadOnlyList<DistribuidorResumenRow> Distribuidores { get; init; } = Array.Empty<DistribuidorResumenRow>();
	}

	/// <summary>
	/// Datos consolidados para el Reporte Ejecutivo General del Dashboard Comercial (PDF / Excel).
	/// </summary>
	public sealed class DashboardEjecutivoReporteData
	{
		public string EtiquetaPeriodo { get; init; } = string.Empty;
		public DateTime FechaInicio { get; init; }
		public DateTime FechaFin { get; init; }
		public IReadOnlyList<DashboardEstadoGeneralRow> EstadoGeneral { get; init; } = Array.Empty<DashboardEstadoGeneralRow>();
		public IReadOnlyList<MetricasMercadoMermaRow> Mercado { get; init; } = Array.Empty<MetricasMercadoMermaRow>();
		public IReadOnlyList<DesempenoVendedorRutaRow> Desempeno { get; init; } = Array.Empty<DesempenoVendedorRutaRow>();
		public IReadOnlyList<ClientesCrecimientoRow> Clientes { get; init; } = Array.Empty<ClientesCrecimientoRow>();
	}
}
