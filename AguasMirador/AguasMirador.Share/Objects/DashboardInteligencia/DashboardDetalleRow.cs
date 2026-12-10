namespace AguasMirador.Share.Objects.DashboardInteligencia
{
	/// <summary>
	/// Fila tipada compartida para drill-downs del dashboard
	/// (<c>spGetProductoDetalle</c>, <c>spGetRutaDetalle</c>, <c>spGetClienteDetalle</c>, <c>spGetPedidoTicket</c>).
	/// Campos no usados por un SP quedan en cero/vacío.
	/// </summary>
	public class DashboardDetalleRow
	{
		public bool bResult { get; set; } = true;
		public string vchMessage { get; set; } = string.Empty;
		public string vchTipoRegistro { get; set; } = string.Empty;
		public string vchEtiqueta { get; set; } = string.Empty;
		public string vchSecundario { get; set; } = string.Empty;
		public DateTime dtFecha { get; set; }
		public int iIdPedido { get; set; }
		public int iIdCliente { get; set; }
		public int iIdVendedor { get; set; }
		public int iIdProducto { get; set; }
		public decimal dcUnidades { get; set; }
		public decimal mImporte { get; set; }
		public decimal mPrecio { get; set; }
		public decimal dcParticipacionPct { get; set; }
		public decimal dcPromedio { get; set; }
		public int iEntero { get; set; }
	}
}
