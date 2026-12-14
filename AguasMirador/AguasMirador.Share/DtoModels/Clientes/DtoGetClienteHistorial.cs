namespace AguasMirador.Share.DtoModels.Clientes
{
	/// <summary>
	/// Parámetros para consultar el ranking de sabores/presentaciones, historial de pedidos y visitas sin venta (TAMIA.spGetClienteHistorial).
	/// </summary>
	public class DtoGetClienteHistorial
	{
		/// <summary>Identificador de empresa (1 por defecto).</summary>
		public int iIdEmpresa { get; set; } = 1;

		/// <summary>Identificador del cliente.</summary>
		public int iIdCliente { get; set; }

		/// <summary>Fecha inicial opcional (null = todo el histórico).</summary>
		public DateTime? dtFechaInicio { get; set; }

		/// <summary>Fecha final opcional (null = todo el histórico).</summary>
		public DateTime? dtFechaFin { get; set; }

		/// <summary>Cantidad máxima de pedidos recientes a devolver (150 por defecto).</summary>
		public int iTopPedidos { get; set; } = 150;
	}
}
