namespace AguasMirador.Share.Objects.DashboardInteligencia
{
	/// <summary>
	/// Fila tipada de <c>TAMIA.spGetDashboardEstadoGeneral</c>
	/// (<c>vchTipoRegistro</c>: KPI | SERIE | RUTA | ALERTA).
	/// </summary>
	public class DashboardEstadoGeneralRow
	{
		public string vchTipoRegistro { get; set; } = string.Empty;
		public string vchClave { get; set; } = string.Empty;
		public string vchEtiqueta { get; set; } = string.Empty;
		public decimal mValor { get; set; }
		public decimal mValorSecundario { get; set; }
		public decimal dcValor { get; set; }
		public decimal dcVariacionPct { get; set; }
		public int iEntero { get; set; }
		public string vchSubtitulo { get; set; } = string.Empty;
		public string vchSeveridad { get; set; } = string.Empty;
		public string vchCategoria { get; set; } = string.Empty;
		public string vchDescripcion { get; set; } = string.Empty;
		public long iIdAlerta { get; set; }
		public string vchEstadoAlerta { get; set; } = string.Empty;
		public DateTime dtUltimaSyncUtc { get; set; }
		public bool bGranularidadHora { get; set; }
	}
}
