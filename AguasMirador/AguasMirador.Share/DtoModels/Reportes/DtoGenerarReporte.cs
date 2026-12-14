namespace AguasMirador.Share.DtoModels.Reportes
{
	/// <summary>
	/// Solicitud unificada para generar un reporte ejecutivo en formato PDF o Excel ('PDF' | 'EXCEL')
	/// para cualquiera de los módulos operativos de Aguas Frescas El Mirador®.
	/// </summary>
	public class DtoGenerarReporte
	{
		/// <summary>Identificador de empresa (1 por defecto).</summary>
		public int iIdEmpresa { get; set; } = 1;

		/// <summary>
		/// Tipo de reporte a generar:
		/// 'CLIENTE_EXPEDIENTE' | 'CLIENTES_GALERIA' | 'DISTRIBUIDOR_DETALLE' | 'DISTRIBUIDORES_RESUMEN' | 'DASHBOARD_EJECUTIVO'.
		/// </summary>
		public string vchTipoReporte { get; set; } = "CLIENTES_GALERIA";

		/// <summary>Formato de salida: 'PDF' o 'EXCEL'.</summary>
		public string vchFormato { get; set; } = "PDF";

		/// <summary>Fecha inicial del periodo analizado.</summary>
		public DateTime dtFechaInicio { get; set; } = DateTime.Today.AddDays(-29);

		/// <summary>Fecha final del periodo analizado.</summary>
		public DateTime dtFechaFin { get; set; } = DateTime.Today;

		/// <summary>Etiqueta legible del periodo (ej. 'Últimos 30 días', 'Este mes', 'Histórico completo').</summary>
		public string vchEtiquetaPeriodo { get; set; } = string.Empty;

		/// <summary>ID del cliente cuando vchTipoReporte == 'CLIENTE_EXPEDIENTE'.</summary>
		public int iIdCliente { get; set; }

		/// <summary>ID del distribuidor/vendedor para filtrar o generar 'DISTRIBUIDOR_DETALLE'.</summary>
		public int iIdVendedor { get; set; }

		/// <summary>ID de zona para filtrar galería o itinerario de ruta.</summary>
		public int iIdZona { get; set; }

		/// <summary>ID de ruta opcional del Dashboard.</summary>
		public int iIdRuta { get; set; }

		/// <summary>Día de la semana (0 = todos, 1 = Lunes .. 7 = Domingo) para galería o hoja de ruta.</summary>
		public int iDiaSemana { get; set; }

		/// <summary>Fecha específica de corrida en modo Replay para 'DISTRIBUIDOR_DETALLE'.</summary>
		public DateTime? dtFechaJornada { get; set; }

		/// <summary>Filtro de búsqueda libre aplicado en pantalla.</summary>
		public string? vchBusqueda { get; set; }

		/// <summary>Filtro de giro comercial aplicado en Galería de Clientes.</summary>
		public string? vchGiro { get; set; }

		/// <summary>Filtro de tendencia aplicado en Galería de Clientes.</summary>
		public string? vchTendencia { get; set; }

		/// <summary>Ordenamiento activo en Galería de Clientes.</summary>
		public string vchOrden { get; set; } = "VENTA_DESC";

		/// <summary>Agrupación temporal ('DIA' | 'SEMANA' | 'MES') para series.</summary>
		public string vchAgrupacion { get; set; } = "SEMANA";

		/// <summary>Indica si el análisis de cliente está en modo Histórico completo.</summary>
		public bool bHistorico { get; set; }
	}
}
