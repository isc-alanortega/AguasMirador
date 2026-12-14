namespace AguasMirador.Share.Objects.Clientes
{
	/// <summary>
	/// Fila tipada (RANKING_SABOR / PEDIDO / VISITA_SIN_VENTA) del historial comercial de un cliente (TAMIA.spGetClienteHistorial).
	/// </summary>
	public class ClienteHistorialRow
	{
		public string vchTipoRegistro { get; set; } = string.Empty;
		public int iIdPedido { get; set; }
		public long biIdHandy { get; set; }
		public int iIdProducto { get; set; }
		public int iIdUsuario { get; set; }
		public DateTime dtFecha { get; set; }
		public string vchHora { get; set; } = string.Empty;
		public string vchSabor { get; set; } = string.Empty;
		public string vchPresentacion { get; set; } = string.Empty;
		public string vchVendedor { get; set; } = string.Empty;
		public string vchMotivo { get; set; } = string.Empty;
		public string vchResumenProductos { get; set; } = string.Empty;
		public decimal dcUnidades { get; set; }
		public decimal dcLitros { get; set; }
		public decimal mImporte { get; set; }
		public decimal dcParticipacionPct { get; set; }
		public int iConteo { get; set; }
	}
}
