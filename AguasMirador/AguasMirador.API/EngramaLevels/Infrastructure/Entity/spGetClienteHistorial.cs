using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entidad Dapper para TAMIA.spGetClienteHistorial.
	/// </summary>
	public class spGetClienteHistorial
	{
		/// <summary>Parámetros de entrada del procedimiento.</summary>
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spGetClienteHistorial"; }
			public int iIdEmpresa { get; set; }
			public int iIdCliente { get; set; }
			public DateTime? dtFechaInicio { get; set; }
			public DateTime? dtFechaFin { get; set; }
			public int iTopPedidos { get; set; } = 150;
		}

		/// <summary>Fila tipada resultante (RANKING_SABOR / PEDIDO / VISITA_SIN_VENTA).</summary>
		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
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
}
