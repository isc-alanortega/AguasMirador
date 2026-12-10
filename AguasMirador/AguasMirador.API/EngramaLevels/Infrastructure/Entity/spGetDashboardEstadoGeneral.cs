using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entity for TAMIA.spGetDashboardEstadoGeneral — KPIs, serie, rutas y alertas.
	/// Repository: GetAllAsync con schema TAMIA.
	/// </summary>
	public class spGetDashboardEstadoGeneral
	{
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spGetDashboardEstadoGeneral"; }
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
			public string vchClave { get; set; } = string.Empty;
			public string vchEtiqueta { get; set; } = string.Empty;
			public decimal mValor { get; set; }
			public decimal mValorSecundario { get; set; }
			public decimal dcValor { get; set; }
			public decimal dcVariacionPct { get; set; }
			public int iEntero { get; set; }
			public string vchSubtitulo { get; set; } = string.Empty;
			public string vchSeveridad { get; set; } = string.Empty;
			public string vchCategoria { get; set; } = string.Empty;
			public string vchDescripcion { get; set; } = string.Empty;
			public long iIdAlerta { get; set; }
			public string vchEstadoAlerta { get; set; } = string.Empty;
			public DateTime dtUltimaSyncUtc { get; set; }
			public bool bGranularidadHora { get; set; }
		}
	}
}
