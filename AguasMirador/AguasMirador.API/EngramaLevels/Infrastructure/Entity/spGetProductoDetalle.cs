using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entity for TAMIA.spGetProductoDetalle — drill-down sabor/presentación en unidades.
	/// </summary>
	public class spGetProductoDetalle
	{
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spGetProductoDetalle"; }
			public int iIdEmpresa { get; set; }
			public DateTime dtFechaInicio { get; set; }
			public DateTime dtFechaFin { get; set; }
			public string vchSabor { get; set; } = string.Empty;
			public string vchPresentacion { get; set; } = string.Empty;
			public int iIdRuta { get; set; }
			public int iIdVendedor { get; set; }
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
			public int iIdVendedor { get; set; }
			public decimal dcUnidades { get; set; }
			public decimal mImporte { get; set; }
			public decimal dcParticipacionPct { get; set; }
			public int iEntero { get; set; }
		}
	}
}
