using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entity for TAMIA.spGetPedidoTicket — cabecera + líneas del pedido.
	/// </summary>
	public class spGetPedidoTicket
	{
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spGetPedidoTicket"; }
			public int iIdEmpresa { get; set; }
			public int iIdPedido { get; set; }
		}

		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public string vchTipoRegistro { get; set; } = string.Empty;
			public string vchEtiqueta { get; set; } = string.Empty;
			public string vchSecundario { get; set; } = string.Empty;
			public DateTime dtFecha { get; set; }
			public int iIdPedido { get; set; }
			public int iIdCliente { get; set; }
			public int iIdProducto { get; set; }
			public decimal dcUnidades { get; set; }
			public decimal mPrecio { get; set; }
			public decimal mImporte { get; set; }
		}
	}
}
