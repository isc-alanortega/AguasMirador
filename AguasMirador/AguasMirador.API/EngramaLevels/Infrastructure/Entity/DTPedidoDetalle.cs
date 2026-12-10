namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Espejo C# de <c>TAMIA.DTPedidoDetalle</c>. El nombre de clase debe coincidir con el UDTT
	/// porque Engrama arma TypeName como <c>{schema}.{elementType.Name}</c>.
	/// </summary>
	public class DTPedidoDetalle
	{
		public long biIdHandyItem { get; set; }
		/// <summary>Id local de producto (0 = resolver por vchProductoCodigo).</summary>
		public int iIdProducto { get; set; }
		public string vchProductoCodigo { get; set; } = string.Empty;
		public decimal dcCantidad { get; set; }
		public decimal dcCantidadEntregada { get; set; }
		public decimal mPrecio { get; set; }
		public decimal mDescuento { get; set; }
		public decimal mTotal { get; set; }
		public bool bDevolucion { get; set; }
		public int iIdMotivoDevolucion { get; set; }
	}
}