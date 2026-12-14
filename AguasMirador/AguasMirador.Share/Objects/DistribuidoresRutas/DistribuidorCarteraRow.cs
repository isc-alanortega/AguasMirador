namespace AguasMirador.Share.Objects.DistribuidoresRutas
{
	/// <summary>
	/// Cliente perteneciente a la cartera asignada de un distribuidor (TAMIA.spGetDistribuidorCartera).
	/// </summary>
	public class DistribuidorCarteraRow
	{
		public int iIdCliente { get; set; }
		public string vchCodigo { get; set; } = string.Empty;
		public string vchCliente { get; set; } = string.Empty;
		public string vchEncargado { get; set; } = string.Empty;
		public string vchTelefono { get; set; } = string.Empty;
		public string vchDireccion { get; set; } = string.Empty;
		public int iIdZona { get; set; }
		public string vchZona { get; set; } = string.Empty;
		public string vchColorZona { get; set; } = "#F27A1A";
		public string vchDiasHabituales { get; set; } = string.Empty;
		public string vchGiro { get; set; } = string.Empty;
		public decimal mTotalCompradoPeriodo { get; set; }
		public decimal dcLitrosPeriodo { get; set; }
		public decimal dcUnidadesPeriodo { get; set; }
		public int iPedidosPeriodo { get; set; }
		public DateTime dtUltimaCompra { get; set; }
		public decimal mUltimoPedido { get; set; }
		public int iIdUltimoPedido { get; set; }
		public int iDiasSinCompra { get; set; }
		public string vchEstadoCliente { get; set; } = string.Empty;
		public bool bTieneGps { get; set; }
		public decimal dcLatitud { get; set; }
		public decimal dcLongitud { get; set; }
		public bool bCompartido { get; set; }
	}
}
