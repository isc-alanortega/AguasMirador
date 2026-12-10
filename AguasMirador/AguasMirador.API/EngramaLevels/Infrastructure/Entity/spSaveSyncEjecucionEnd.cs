using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entity for TAIMA.spSaveSyncEjecucionEnd — cierra la ejecución abierta con Start (totales, mensaje, éxito).
	/// </summary>
	public class spSaveSyncEjecucionEnd
	{
		/// <summary>Parámetros del SP (nombres idénticos a los @parámetros SQL).</summary>
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSaveSyncEjecucionEnd"; }
			public long iIdSyncEjecucion { get; set; }
			public int iRegistrosLeidos { get; set; }
			public int iRegistrosUpsert { get; set; }
			public int iRegistrosError { get; set; }
			public string vchMensaje { get; set; } = string.Empty;
			public bool bOk { get; set; }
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
