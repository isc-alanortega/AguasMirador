namespace AguasMirador.Share.Objects.DashboardInteligencia
{
	/// <summary>
	/// Fila tipada de <c>TAMIA.spGetClientesCrecimiento</c>
	/// (<c>vchTipoRegistro</c>: KPI | PARETO | SEGMENTO | ZONA | RIESGO | COHORTE).
	/// </summary>
	public class ClientesCrecimientoRow
	{
		public string vchTipoRegistro { get; set; } = string.Empty;
		public string vchClave { get; set; } = string.Empty;
		public string vchEtiqueta { get; set; } = string.Empty;
		public string vchSegmento { get; set; } = string.Empty;
		public string vchZona { get; set; } = string.Empty;
		public string vchVendedor { get; set; } = string.Empty;
		public decimal mValor { get; set; }
		public decimal dcValor { get; set; }
		public decimal dcValorSecundario { get; set; }
		public int iEntero { get; set; }
		/// <summary>iIdCliente en PARETO/RIESGO para abrir detalle.</summary>
		public int iIdEntidad { get; set; }
		public string vchEstado { get; set; } = string.Empty;
		public string vchSubtitulo { get; set; } = string.Empty;
	}
}
