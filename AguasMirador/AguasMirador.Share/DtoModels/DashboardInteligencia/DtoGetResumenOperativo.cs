namespace AguasMirador.Share.DtoModels.DashboardInteligencia
{
	/// <summary>
	/// Entrada para <c>TAMIA.spGetResumenOperativoMedioDia</c> (Copiloto MCP).
	/// </summary>
	public class DtoGetResumenOperativo
	{
		/// <summary>Empresa multi-tenant (seed inicial = 1).</summary>
		public int iIdEmpresa { get; set; } = 1;

		/// <summary>Fecha de negocio; si es null/min el SP usa hoy local.</summary>
		public DateTime? dtFecha { get; set; }

		/// <summary>Vendedor; 0 = todos los habilitados.</summary>
		public int iIdVendedor { get; set; }
	}
}
