using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entity for TAIMA.spSaveSyncEjecucionStart — abre un registro de ejecución de sync por recurso.
	/// </summary>
	public class spSaveSyncEjecucionStart
	{
		/// <summary>Parámetros del SP (nombres idénticos a los @parámetros SQL).</summary>
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSaveSyncEjecucionStart"; }
			public int iIdEmpresa { get; set; }
			public string vchRecurso { get; set; } = string.Empty;
		}

		/// <summary>Resultado del SP (bResult/vchMessage + datos).</summary>
		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public long iIdSyncEjecucion { get; set; }
		}
	}
}
