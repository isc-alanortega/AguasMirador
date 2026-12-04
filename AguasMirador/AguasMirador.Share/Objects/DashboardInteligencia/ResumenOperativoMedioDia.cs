namespace AguasMirador.Share.Objects.DashboardInteligencia
{
	/// <summary>
	/// Snapshot operativo del día para Copiloto MCP.
	/// </summary>
	public class ResumenOperativoMedioDia
	{
		public int iIdVendedor { get; set; }
		public string vchVendedor { get; set; } = string.Empty;
		public decimal mVentaDia { get; set; }
		public int iPedidosDia { get; set; }
		public decimal mCobranzaDia { get; set; }
		public int iVisitasDia { get; set; }
		public DateTime dtUltimoCheckInUtc { get; set; }
		public decimal dcUltimaLat { get; set; }
		public decimal dcUltimaLon { get; set; }
		public bool bRutaAbierta { get; set; }
		public int iIdRuta { get; set; }
		public string vchResumenTexto { get; set; } = string.Empty;
	}
}
