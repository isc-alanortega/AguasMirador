using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entity for TAIMA.spGetResumenOperativoMedioDia — lectura rápida Copiloto MCP.
	/// </summary>
	public class spGetResumenOperativoMedioDia
	{
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spGetResumenOperativoMedioDia"; }
			public int iIdEmpresa { get; set; }
			public DateTime? dtFecha { get; set; }
			public int iIdVendedor { get; set; }
		}

		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public int iIdVendedor { get; set; }
			public string vchVendedor { get; set; } = string.Empty;
			public decimal mVentaDia { get; set; }
			public int iPedidosDia { get; set; }
			public decimal mCobranzaDia { get; set; }
			public int iVisitasDia { get; set; }
			public DateTime dtUltimoCheckInUtc { get; set; }
			public decimal dcUltimaLat { get; set; }
			public decimal dcUltimaLon { get; set; }
			public bool bRutaAbierta { get; set; }
			public int iIdRuta { get; set; }
			public string vchResumenTexto { get; set; } = string.Empty;
		}
	}
}
