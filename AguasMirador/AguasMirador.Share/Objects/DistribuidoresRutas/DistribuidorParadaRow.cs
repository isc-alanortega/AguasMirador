namespace AguasMirador.Share.Objects.DistribuidoresRutas
{
	/// <summary>
	/// Parada secuencial (#1..#N) de una ruta de distribución para listado e hito en mapa Leaflet (TAMIA.spGetDistribuidorRutaItinerario).
	/// </summary>
	public class DistribuidorParadaRow
	{
		public int iOrden { get; set; }
		public int iIdCliente { get; set; }
		public string vchCodigoCliente { get; set; } = string.Empty;
		public string vchCliente { get; set; } = string.Empty;
		public string vchEncargado { get; set; } = string.Empty;
		public string vchTelefono { get; set; } = string.Empty;
		public string vchGiro { get; set; } = string.Empty;
		public int iIdZona { get; set; }
		public string vchZona { get; set; } = string.Empty;
		public string vchColorZona { get; set; } = "#F27A1A";
		public string vchDireccion { get; set; } = string.Empty;
		public bool bTieneGps { get; set; }
		public decimal dcLatitud { get; set; }
		public decimal dcLongitud { get; set; }
		public string vchHorarioHabitual { get; set; } = string.Empty;
		public string vchFrecuencia { get; set; } = string.Empty;
		public DateTime dtUltimoPedido { get; set; }
		public decimal mUltimoPedido { get; set; }
		public int iIdUltimoPedido { get; set; }
		public int iDiasSinCompra { get; set; }
		public string vchEstadoCliente { get; set; } = string.Empty;
		public string vchResultadoVisita { get; set; } = string.Empty;
		public int iMinutosEstancia { get; set; }
	}
}
