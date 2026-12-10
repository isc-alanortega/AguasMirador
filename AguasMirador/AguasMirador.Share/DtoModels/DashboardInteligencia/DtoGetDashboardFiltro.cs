namespace AguasMirador.Share.DtoModels.DashboardInteligencia
{
	/// <summary>
	/// Filtro compartido de periodo/ruta/vendedor para los tabs del dashboard TAIMA.
	/// </summary>
	public class DtoGetDashboardFiltro
	{
		/// <summary>Empresa multi-tenant (seed inicial = 1).</summary>
		public int iIdEmpresa { get; set; } = 1;

		/// <summary>Inicio del periodo de negocio (DATE).</summary>
		public DateTime dtFechaInicio { get; set; }

		/// <summary>Fin del periodo de negocio (DATE).</summary>
		public DateTime dtFechaFin { get; set; }

		/// <summary>Ruta; 0 = todas.</summary>
		public int iIdRuta { get; set; }

		/// <summary>Vendedor/usuario Handy; 0 = todos.</summary>
		public int iIdVendedor { get; set; }
	}
}
