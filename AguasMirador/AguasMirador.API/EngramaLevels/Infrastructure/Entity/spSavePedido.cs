using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entity for TAIMA.spSavePedido — upsert de Pedido + reemplazo del detalle vía TVP @Detalle (TAIMA.DTPedidoDetalle).
	/// </summary>
	public class spSavePedido
	{
		/// <summary>Parámetros del SP (nombres idénticos a los @parámetros SQL).</summary>
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSavePedido"; }
			public int iIdEmpresa { get; set; }
			public long biIdHandy { get; set; }
			public string vchExternalId { get; set; } = string.Empty;
			public long biIdHandyCliente { get; set; }
			public string vchClienteCodigo { get; set; } = string.Empty;
			public long biIdHandyUsuario { get; set; }
			public long biIdHandyRuta { get; set; }
			public string vchTipoVenta { get; set; } = "PRESALE";
			public string vchEstatusOperativo { get; set; } = string.Empty;
			public string vchTipoPagoRuta { get; set; } = string.Empty;
			public decimal mTotal { get; set; }
			public decimal dcLatitud { get; set; }
			public decimal dcLongitud { get; set; }
			public bool bCapturadoEnSitio { get; set; }
			public DateTime? dtCapturaUtc { get; set; }
			public DateTime? dtServidorUtc { get; set; }
			public DateTime? dtEntregaProgramada { get; set; }
			public bool bDeleted { get; set; }
			
			/// <summary>Maps to @Detalle TAIMA.DTPedidoDetalle READONLY (nunca null).</summary>
			public IEnumerable<DTPedidoDetalle> Detalle { get; set; } = new List<DTPedidoDetalle>();
		}

		/// <summary>Resultado del SP (bResult/vchMessage + datos).</summary>
		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public int iIdPedido { get; set; }
		}
	}
}
