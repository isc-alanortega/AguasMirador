namespace AguasMirador.Share.DtoModels.DashboardInteligencia
{
	/// <summary>
	/// Filtro para drill-down de sabor + presentación (solo unidades).
	/// </summary>
	public class DtoGetProductoDetalle
	{
		/// <summary>Empresa multi-tenant (seed = 1).</summary>
		public int iIdEmpresa { get; set; } = 1;

		/// <summary>Inicio del periodo de negocio.</summary>
		public DateTime dtFechaInicio { get; set; }

		/// <summary>Fin del periodo de negocio.</summary>
		public DateTime dtFechaFin { get; set; }

		/// <summary>Sabor (ProductoAtributo.vchSabor).</summary>
		public string vchSabor { get; set; } = string.Empty;

		/// <summary>Presentación (ProductoAtributo.vchPresentacion).</summary>
		public string vchPresentacion { get; set; } = string.Empty;

		/// <summary>Ruta; 0 = todas.</summary>
		public int iIdRuta { get; set; }

		/// <summary>Vendedor; 0 = todos.</summary>
		public int iIdVendedor { get; set; }
	}
}
