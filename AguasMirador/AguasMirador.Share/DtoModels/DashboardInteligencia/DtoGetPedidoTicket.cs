namespace AguasMirador.Share.DtoModels.DashboardInteligencia
{
	/// <summary>
	/// Solicitud de ticket (cabecera + líneas) de un pedido.
	/// </summary>
	public class DtoGetPedidoTicket
	{
		/// <summary>Empresa multi-tenant (seed = 1).</summary>
		public int iIdEmpresa { get; set; } = 1;

		/// <summary>Identificador del pedido.</summary>
		public int iIdPedido { get; set; }
	}
}
