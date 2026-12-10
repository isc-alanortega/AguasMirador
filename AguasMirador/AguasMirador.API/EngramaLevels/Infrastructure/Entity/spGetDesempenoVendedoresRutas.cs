using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entity for TAMIA.spGetDesempenoVendedoresRutas — ranking vendedor y motivos sin venta.
	/// </summary>
	public class spGetDesempenoVendedoresRutas
	{
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spGetDesempenoVendedoresRutas"; }
			public int iIdEmpresa { get; set; }
			public DateTime dtFechaInicio { get; set; }
			public DateTime dtFechaFin { get; set; }
			public int iIdRuta { get; set; }
			public int iIdVendedor { get; set; }
		}

		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public string vchTipoRegistro { get; set; } = string.Empty;
			public int iIdVendedor { get; set; }
			public string vchVendedor { get; set; } = string.Empty;
			public int iIdRuta { get; set; }
			public string vchRuta { get; set; } = string.Empty;
			public int iClientesVisitados { get; set; }
			public int iClientesAsignados { get; set; }
			public int iPedidos { get; set; }
			public decimal mVenta { get; set; }
			public decimal mMeta { get; set; }
			public decimal dcPctAvanceMeta { get; set; }
			public decimal dcEfectividadPct { get; set; }
			public decimal mTicketPromedio { get; set; }
			public decimal mMerma { get; set; }
			public decimal dcPctMerma { get; set; }
			public decimal mDevolucion { get; set; }
			public decimal mCobranza { get; set; }
			public int iMinutosVisitaPromedio { get; set; }
			public decimal dcPctGeocercaOk { get; set; }
			public decimal dcKmRecorridos { get; set; }
			public string vchSemaforo { get; set; } = string.Empty;
			public string vchMotivoSinVenta { get; set; } = string.Empty;
			public int iCantidadMotivo { get; set; }
		}
	}
}
