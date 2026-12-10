namespace AguasMirador.Share.Objects.DashboardInteligencia
{
	/// <summary>
	/// Resultado de lectura/escritura de <c>TAIMA.AnalisisIACache</c>.
	/// </summary>
	public class AnalisisIACache
	{
		public long iIdAnalisisIACache { get; set; }
		public string vchTipo { get; set; } = string.Empty;
		public string vchClaveCache { get; set; } = string.Empty;
		public string vchHashEntrada { get; set; } = string.Empty;
		public string nvchJsonSalida { get; set; } = string.Empty;
		public string vchResumenCorto { get; set; } = string.Empty;
		public string vchProveedor { get; set; } = string.Empty;
		public string vchModelo { get; set; } = string.Empty;
		public decimal mCostoEstimado { get; set; }
		public DateTime dtGeneradoUtc { get; set; }
		public DateTime dtExpiracionUtc { get; set; }
		public bool bVigente { get; set; }
		public bool bExpirado { get; set; }
	}
}
