namespace AguasMirador.Share.DtoModels.DashboardInteligencia
{
	/// <summary>
	/// Filtro para historial / promedio de un cliente (agrupación día|semana|mes|año).
	/// </summary>
	public class DtoGetClienteDetalle
	{
		/// <summary>Empresa multi-tenant (seed = 1).</summary>
		public int iIdEmpresa { get; set; } = 1;

		/// <summary>Inicio del periodo de negocio.</summary>
		public DateTime dtFechaInicio { get; set; }

		/// <summary>Fin del periodo de negocio.</summary>
		public DateTime dtFechaFin { get; set; }

		/// <summary>Cliente a detallar.</summary>
		public int iIdCliente { get; set; }

		/// <summary>Agrupación de la serie: DIA | SEMANA | MES | ANIO.</summary>
		public string vchAgrupacion { get; set; } = "DIA";
	}
}
