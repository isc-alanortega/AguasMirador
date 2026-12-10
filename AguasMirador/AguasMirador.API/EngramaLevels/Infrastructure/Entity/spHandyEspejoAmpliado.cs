using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>Entity TAMIA.spSaveListaPrecio.</summary>
	public class spSaveListaPrecio
	{
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSaveListaPrecio"; }
			public int iIdEmpresa { get; set; }
			public long biIdHandy { get; set; }
			public string vchCodigo { get; set; } = string.Empty;
			public string vchDescripcion { get; set; } = string.Empty;
			public bool bEnabled { get; set; } = true;
			public bool bDeleted { get; set; }
			public string nvchJsonRaw { get; set; } = string.Empty;
		}

		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public int iIdListaPrecio { get; set; }
		}
	}

	/// <summary>Entity TAMIA.spSavePrecioClienteProducto.</summary>
	public class spSavePrecioClienteProducto
	{
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSavePrecioClienteProducto"; }
			public int iIdEmpresa { get; set; }
			public long biIdHandy { get; set; }
			public string vchClienteCodigo { get; set; } = string.Empty;
			public string vchProductoCodigo { get; set; } = string.Empty;
			public decimal mPrecio { get; set; }
			public bool bEnabled { get; set; } = true;
			public bool bDeleted { get; set; }
			public string nvchJsonRaw { get; set; } = string.Empty;
		}

		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public int iIdPrecioClienteProducto { get; set; }
		}
	}

	/// <summary>Entity TAMIA.spSaveMetaVenta.</summary>
	public class spSaveMetaVenta
	{
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSaveMetaVenta"; }
			public int iIdEmpresa { get; set; }
			public long biIdHandy { get; set; }
			public long biIdHandyUsuario { get; set; }
			public decimal mMeta { get; set; }
			public string vchPeriodicidad { get; set; } = string.Empty;
			public DateTime? dtInicio { get; set; }
			public bool bDeleted { get; set; }
		}

		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public int iIdMetaVenta { get; set; }
		}
	}

	/// <summary>Entity TAMIA.spSaveUsuarioDistanciaDiaria.</summary>
	public class spSaveUsuarioDistanciaDiaria
	{
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSaveUsuarioDistanciaDiaria"; }
			public int iIdEmpresa { get; set; }
			public long biIdHandyUsuario { get; set; }
			public DateTime? dtFecha { get; set; }
			public decimal dcKmRecorridos { get; set; }
		}

		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public int iIdUsuarioDistanciaDiaria { get; set; }
		}
	}

	/// <summary>Entity TAMIA.spSaveInventarioHandy.</summary>
	public class spSaveInventarioHandy
	{
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSaveInventarioHandy"; }
			public int iIdEmpresa { get; set; }
			public long biIdHandy { get; set; }
			public long biIdHandyUsuario { get; set; }
			public string vchProductoCodigo { get; set; } = string.Empty;
			public decimal dcCantidad { get; set; }
			public string nvchJsonRaw { get; set; } = string.Empty;
		}

		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public int iIdInventarioHandy { get; set; }
		}
	}

	/// <summary>Entity TAMIA.spClearInventarioHandy.</summary>
	public class spClearInventarioHandy
	{
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spClearInventarioHandy"; }
			public int iIdEmpresa { get; set; }
		}

		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
		}
	}

	/// <summary>Entity TAMIA.spSaveImpuestoHandy.</summary>
	public class spSaveImpuestoHandy
	{
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSaveImpuestoHandy"; }
			public int iIdEmpresa { get; set; }
			public long biIdHandy { get; set; }
			public string vchCodigo { get; set; } = string.Empty;
			public string vchDescripcion { get; set; } = string.Empty;
			public decimal dcTasa { get; set; }
			public bool bEnabled { get; set; } = true;
			public string nvchJsonRaw { get; set; } = string.Empty;
		}

		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public int iIdImpuestoHandy { get; set; }
		}
	}

	/// <summary>Entity TAMIA.spSaveSatCatalogoHandy.</summary>
	public class spSaveSatCatalogoHandy
	{
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSaveSatCatalogoHandy"; }
			public int iIdEmpresa { get; set; }
			public string vchTipo { get; set; } = string.Empty;
			public string vchCodigo { get; set; } = string.Empty;
			public string vchDescripcion { get; set; } = string.Empty;
			public string nvchJsonRaw { get; set; } = string.Empty;
		}

		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public int iIdSatCatalogoHandy { get; set; }
		}
	}

	/// <summary>Entity TAMIA.spSavePedidoConciliacion.</summary>
	public class spSavePedidoConciliacion
	{
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSavePedidoConciliacion"; }
			public int iIdEmpresa { get; set; }
			public long biIdHandyPedido { get; set; }
			public string nvchJsonRaw { get; set; } = string.Empty;
		}

		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public int iIdPedidoConciliacion { get; set; }
		}
	}

	/// <summary>Entity TAMIA.spSaveNotaCreditoHandy.</summary>
	public class spSaveNotaCreditoHandy
	{
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSaveNotaCreditoHandy"; }
			public int iIdEmpresa { get; set; }
			public long biIdHandy { get; set; }
			public string vchClienteCodigo { get; set; } = string.Empty;
			public decimal mMonto { get; set; }
			public DateTime? dtRegistroUtc { get; set; }
			public string nvchJsonRaw { get; set; } = string.Empty;
		}

		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public int iIdNotaCreditoHandy { get; set; }
		}
	}

	/// <summary>Entity TAMIA.spSavePromocionHandy.</summary>
	public class spSavePromocionHandy
	{
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSavePromocionHandy"; }
			public int iIdEmpresa { get; set; }
			public long biIdHandy { get; set; }
			public string vchCodigo { get; set; } = string.Empty;
			public string vchDescripcion { get; set; } = string.Empty;
			public bool bEnabled { get; set; } = true;
			public string nvchJsonRaw { get; set; } = string.Empty;
		}

		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public int iIdPromocionHandy { get; set; }
		}
	}

	/// <summary>Entity TAMIA.spSaveEntregaHandy.</summary>
	public class spSaveEntregaHandy
	{
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSaveEntregaHandy"; }
			public int iIdEmpresa { get; set; }
			public long biIdHandy { get; set; }
			public long biIdHandyUsuario { get; set; }
			public long biIdHandyPedido { get; set; }
			public DateTime? dtRegistroUtc { get; set; }
			public string nvchJsonRaw { get; set; } = string.Empty;
		}

		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public int iIdEntregaHandy { get; set; }
		}
	}

	/// <summary>Entity TAMIA.spSaveVisitaProgramadaHandy.</summary>
	public class spSaveVisitaProgramadaHandy
	{
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSaveVisitaProgramadaHandy"; }
			public int iIdEmpresa { get; set; }
			public long biIdHandy { get; set; }
			public string vchClienteCodigo { get; set; } = string.Empty;
			public long biIdHandyUsuario { get; set; }
			public DateTime? dtProgramadaUtc { get; set; }
			public string nvchJsonRaw { get; set; } = string.Empty;
		}

		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public int iIdVisitaProgramadaHandy { get; set; }
		}
	}

	/// <summary>Entity TAMIA.spSaveMovimientoInventarioHandy.</summary>
	public class spSaveMovimientoInventarioHandy
	{
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSaveMovimientoInventarioHandy"; }
			public int iIdEmpresa { get; set; }
			public long biIdHandy { get; set; }
			public string vchProductoCodigo { get; set; } = string.Empty;
			public decimal dcCantidad { get; set; }
			public string vchTipo { get; set; } = string.Empty;
			public DateTime? dtRegistroUtc { get; set; }
			public string nvchJsonRaw { get; set; } = string.Empty;
		}

		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public int iIdMovimientoInventarioHandy { get; set; }
		}
	}
}
