using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entity for TAIMA.spSaveCategoriaCliente — upsert idempotente de categoría de cliente espejo Handy por (iIdEmpresa, biIdHandy).
	/// </summary>
	public class spSaveCategoriaCliente
	{
		/// <summary>Parámetros del SP (nombres idénticos a los @parámetros SQL).</summary>
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSaveCategoriaCliente"; }
			public int iIdEmpresa { get; set; }
			public long biIdHandy { get; set; }
			public string vchDescripcion { get; set; } = string.Empty;
			public bool bEnabled { get; set; } = true;
			public bool bDeleted { get; set; }
		}

		/// <summary>Resultado del SP (bResult/vchMessage + datos).</summary>
		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public int iIdCategoriaCliente { get; set; }
		}
	}
}
