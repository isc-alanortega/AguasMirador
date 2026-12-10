using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entity for TAMIA.spGetAnalisisIACache — caché LLM vigente no expirada.
	/// </summary>
	public class spGetAnalisisIACache
	{
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spGetAnalisisIACache"; }
			public int iIdEmpresa { get; set; }
			public string vchClaveCache { get; set; } = string.Empty;
			public string vchHashEntrada { get; set; } = string.Empty;
			public string vchTipo { get; set; } = string.Empty;
		}

		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public long iIdAnalisisIACache { get; set; }
			public string vchTipo { get; set; } = string.Empty;
			public string vchClaveCache { get; set; } = string.Empty;
			public string vchHashEntrada { get; set; } = string.Empty;
			public string nvchJsonSalida { get; set; } = string.Empty;
			public string vchResumenCorto { get; set; } = string.Empty;
			public string vchProveedor { get; set; } = string.Empty;
			public string vchModelo { get; set; } = string.Empty;
			public decimal mCostoEstimado { get; set; }
			public DateTime dtGeneradoUtc { get; set; }
			public DateTime dtExpiracionUtc { get; set; }
			public bool bVigente { get; set; }
			public bool bExpirado { get; set; }
		}
	}
}
