using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entity for TAMIA.spSaveResultadoVisita — upsert de resultado de visita espejo Handy (bEfectivo = visita con venta).
	/// </summary>
	public class spSaveResultadoVisita
	{
		/// <summary>Parámetros del SP (nombres idénticos a los @parámetros SQL).</summary>
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSaveResultadoVisita"; }
			public int iIdEmpresa { get; set; }
			public long biIdHandy { get; set; }
			public string vchCodigo { get; set; } = string.Empty;
			public string vchDescripcion { get; set; } = string.Empty;
			public bool bEfectivo { get; set; }
			public bool bEnabled { get; set; } = true;
			public bool bDeleted { get; set; }
		}

		/// <summary>Resultado del SP (bResult/vchMessage + datos).</summary>
		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public int iIdResultadoVisita { get; set; }
		}
	}
}
