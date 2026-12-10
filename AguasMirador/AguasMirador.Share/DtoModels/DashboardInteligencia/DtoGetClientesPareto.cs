namespace AguasMirador.Share.DtoModels.DashboardInteligencia
{
	/// <summary>
	/// Filtro paginado del ranking Pareto (clientes por venta).
	/// </summary>
	public class DtoGetClientesPareto
	{
		/// <summary>Empresa multi-tenant (seed = 1).</summary>
		public int iIdEmpresa { get; set; } = 1;

		/// <summary>Inicio del periodo de negocio.</summary>
		public DateTime dtFechaInicio { get; set; }

		/// <summary>Fin del periodo de negocio.</summary>
		public DateTime dtFechaFin { get; set; }

		/// <summary>Ruta; 0 = todas.</summary>
		public int iIdRuta { get; set; }

		/// <summary>Vendedor; 0 = todos.</summary>
		public int iIdVendedor { get; set; }

		/// <summary>Filas a saltar (0, 20, 40…).</summary>
		public int iOffset { get; set; }

		/// <summary>Tamaño de página (default 20).</summary>
		public int iPageSize { get; set; } = 20;

		/// <summary>Filtro por nombre de cliente (LIKE); vacío = sin filtro de texto.</summary>
		public string vchBusqueda { get; set; } = string.Empty;
	}
}
