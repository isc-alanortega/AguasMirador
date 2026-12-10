namespace AguasMirador.Share.DtoModels.DashboardInteligencia
{
	/// <summary>
	/// Filtro para drill-down de ruta/vendedor (productos, pedidos, motivos).
	/// </summary>
	public class DtoGetRutaDetalle
	{
		/// <summary>Empresa multi-tenant (seed = 1).</summary>
		public int iIdEmpresa { get; set; } = 1;

		/// <summary>Inicio del periodo de negocio.</summary>
		public DateTime dtFechaInicio { get; set; }

		/// <summary>Fin del periodo de negocio.</summary>
		public DateTime dtFechaFin { get; set; }

		/// <summary>Ruta; 0 = no filtrar por ruta.</summary>
		public int iIdRuta { get; set; }

		/// <summary>Vendedor; 0 = no filtrar por vendedor. Al menos ruta o vendedor &gt; 0.</summary>
		public int iIdVendedor { get; set; }
	}
}
