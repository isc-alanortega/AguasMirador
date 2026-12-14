namespace AguasMirador.Share.DtoModels.DistribuidoresRutas
{
	/// <summary>
	/// Filtro para consultar la cartera completa de clientes asignados a un distribuidor (TAMIA.spGetDistribuidorCartera).
	/// </summary>
	public class DtoGetDistribuidorCartera
	{
		/// <summary>Identificador de empresa (1 por defecto).</summary>
		public int iIdEmpresa { get; set; } = 1;

		/// <summary>Identificador del distribuidor.</summary>
		public int iIdUsuario { get; set; }

		/// <summary>Fecha inicial del periodo comercial.</summary>
		public DateTime dtFechaInicio { get; set; } = DateTime.Today.AddDays(-29);

		/// <summary>Fecha final del periodo comercial.</summary>
		public DateTime dtFechaFin { get; set; } = DateTime.Today;

		/// <summary>Zona opcional para filtrar la cartera (0 = todas).</summary>
		public int iIdZona { get; set; }

		/// <summary>Texto libre de búsqueda (cliente, código, encargado, dirección o zona).</summary>
		public string? vchBusqueda { get; set; }
	}
}
