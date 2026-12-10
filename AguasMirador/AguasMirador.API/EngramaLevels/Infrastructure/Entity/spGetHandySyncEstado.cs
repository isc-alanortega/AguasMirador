using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entity for TAMIA.spGetHandySyncEstado — estado de config + última ejecución + conteos del espejo Handy (1 fila).
	/// </summary>
	public class spGetHandySyncEstado
	{
		/// <summary>Parámetros del SP (nombres idénticos a los @parámetros SQL).</summary>
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spGetHandySyncEstado"; }
			public int iIdEmpresa { get; set; }
		}

		/// <summary>Resultado del SP (bResult/vchMessage + datos).</summary>
		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public bool bTieneToken { get; set; }
			public bool bAutoSync { get; set; }
			public int iBackfillDias { get; set; }
			public DateTime dtUltimaSyncUtc { get; set; }
			public string vchUltimoRecurso { get; set; } = string.Empty;
			public string vchUltimoMensaje { get; set; } = string.Empty;
			public int iPedidos { get; set; }
			public int iClientes { get; set; }
			public int iProductos { get; set; }
			public int iUsuarios { get; set; }
			public int iCobranzas { get; set; }
			public int iVisitas { get; set; }
		}
	}
}
