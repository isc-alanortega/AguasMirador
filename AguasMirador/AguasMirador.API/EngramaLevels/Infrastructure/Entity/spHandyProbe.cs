using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>Entity TAMIA.spSaveHandyProbeRunStart.</summary>
	public class spSaveHandyProbeRunStart
	{
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSaveHandyProbeRunStart"; }
			public int iIdEmpresa { get; set; }
		}

		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public long iIdHandyProbeRun { get; set; }
		}
	}

	/// <summary>Entity TAMIA.spSaveHandyProbeRunEnd.</summary>
	public class spSaveHandyProbeRunEnd
	{
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSaveHandyProbeRunEnd"; }
			public long iIdHandyProbeRun { get; set; }
			public int iEndpointsOk { get; set; }
			public int iEndpointsConDatos { get; set; }
			public int iEndpointsError { get; set; }
			public string vchEstado { get; set; } = "Done";
			public string vchMessage { get; set; } = string.Empty;
		}

		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public long iIdHandyProbeRun { get; set; }
		}
	}

	/// <summary>Entity TAMIA.spSaveHandyProbeResult.</summary>
	public class spSaveHandyProbeResult
	{
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSaveHandyProbeResult"; }
			public long iIdHandyProbeRun { get; set; }
			public string vchGrupo { get; set; } = string.Empty;
			public string vchEndpoint { get; set; } = string.Empty;
			public string vchMetodo { get; set; } = "GET";
			public int iHttpStatus { get; set; }
			public int iFilas { get; set; }
			public bool bTieneDatos { get; set; }
			public string vchError { get; set; } = string.Empty;
			public string nvchSampleJson { get; set; } = string.Empty;
			public string vchCamposPoblados { get; set; } = string.Empty;
		}

		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public long iIdHandyProbeResult { get; set; }
		}
	}

	/// <summary>Entity TAMIA.spGetHandyProbeLastRun (filas RUN|RESULT).</summary>
	public class spGetHandyProbeLastRun
	{
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spGetHandyProbeLastRun"; }
			public int iIdEmpresa { get; set; }
		}

		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public string vchTipoRegistro { get; set; } = string.Empty;
			public long iIdHandyProbeRun { get; set; }
			public DateTime? dtInicioUtc { get; set; }
			public DateTime? dtFinUtc { get; set; }
			public int iEndpointsOk { get; set; }
			public int iEndpointsConDatos { get; set; }
			public int iEndpointsError { get; set; }
			public string vchEstado { get; set; } = string.Empty;
			public string vchMessageRun { get; set; } = string.Empty;
			public string vchGrupo { get; set; } = string.Empty;
			public string vchEndpoint { get; set; } = string.Empty;
			public int iHttpStatus { get; set; }
			public int iFilas { get; set; }
			public bool bTieneDatos { get; set; }
			public string vchError { get; set; } = string.Empty;
			public string vchCamposPoblados { get; set; } = string.Empty;
			public string nvchSampleJson { get; set; } = string.Empty;
		}
	}
}
