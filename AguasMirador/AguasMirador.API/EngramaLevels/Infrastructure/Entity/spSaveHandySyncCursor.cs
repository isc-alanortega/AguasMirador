using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entity for TAIMA.spSaveHandySyncCursor — upsert checkpoint del Worker Handy.
	/// </summary>
	public class spSaveHandySyncCursor
	{
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSaveHandySyncCursor"; }
			public int iIdEmpresa { get; set; }
			public string vchRecurso { get; set; } = string.Empty;
			public string vchFiltroFecha { get; set; } = string.Empty;
			public DateTime dtCursorUtc { get; set; }
			public int iPagina { get; set; }
			public bool bBackfillCompleto { get; set; }
			public string vchHashEstado { get; set; } = string.Empty;
		}

		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public int iIdSyncCursor { get; set; }
		}
	}
}
