namespace AguasMirador.Share.Objects.DashboardInteligencia
{
	/// <summary>
	/// Fila tipada de <c>TAMIA.spGetMetricasMercadoYMerma</c>
	/// (<c>vchTipoRegistro</c>: SABOR | GIRO).
	/// </summary>
	public class MetricasMercadoMermaRow
	{
		public string vchTipoRegistro { get; set; } = string.Empty;
		public string vchSabor { get; set; } = string.Empty;
		public string vchPresentacion { get; set; } = string.Empty;
		public string vchGiro { get; set; } = string.Empty;
		/// <summary>Unidades vendidas (SUM dcCantidad). Nombre histórico dcLitros; ya no es volumen en litros.</summary>
		public decimal dcLitros { get; set; }
		public decimal mVenta { get; set; }
		public decimal mDevolucion { get; set; }
		public decimal mMerma { get; set; }
		public decimal dcPctMerma { get; set; }
		public decimal dcPctDevolucion { get; set; }
		public string vchTendencia { get; set; } = string.Empty;
	}
}
