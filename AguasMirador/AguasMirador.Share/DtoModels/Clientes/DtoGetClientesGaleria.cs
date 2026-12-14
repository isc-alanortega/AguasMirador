namespace AguasMirador.Share.DtoModels.Clientes
{
	/// <summary>
	/// Parámetros de búsqueda, filtrado, ordenamiento y paginación para la galería de clientes (TAMIA.spGetClientesGaleria).
	/// </summary>
	public class DtoGetClientesGaleria
	{
		/// <summary>Identificador de empresa (1 por defecto).</summary>
		public int iIdEmpresa { get; set; } = 1;

		/// <summary>Fecha inicial del periodo comercial a evaluar.</summary>
		public DateTime dtFechaInicio { get; set; } = DateTime.Today.AddDays(-29);

		/// <summary>Fecha final del periodo comercial a evaluar.</summary>
		public DateTime dtFechaFin { get; set; } = DateTime.Today;

		/// <summary>Búsqueda libre por nombre, contacto, código, dirección, teléfono o zona.</summary>
		public string? vchBusqueda { get; set; }

		/// <summary>Filtro por repartidor/vendedor asignado (0 = todos).</summary>
		public int iIdVendedor { get; set; }

		/// <summary>Filtro por zona operativa (0 = todas).</summary>
		public int iIdZona { get; set; }

		/// <summary>Filtro por día habitual de visita (0 = todos, 1 = Lunes .. 7 = Domingo).</summary>
		public int iDiaSemana { get; set; }

		/// <summary>Filtro por giro comercial (null/'TODOS', 'SIN_GIRO' o nombre del giro).</summary>
		public string? vchGiro { get; set; }

		/// <summary>Filtro por estatus/tendencia (null/'TODOS', 'CRECIMIENTO', 'ESTABLE', 'BAJANDO', 'RIESGO', 'NUEVO', 'SIN_COMPRAS').</summary>
		public string? vchTendencia { get; set; }

		/// <summary>Criterio de ordenamiento ('VENTA_DESC', 'NOMBRE_ASC', 'ULTIMA_COMPRA', 'DIAS_SIN_COMPRA', 'VARIACION_DESC', 'VARIACION_ASC').</summary>
		public string vchOrden { get; set; } = "VENTA_DESC";

		/// <summary>Desplazamiento 0-based para paginación.</summary>
		public int iOffset { get; set; }

		/// <summary>Tamaño de página (24 por defecto).</summary>
		public int iPageSize { get; set; } = 24;
	}
}
