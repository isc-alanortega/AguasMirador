using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entity for TAMIA.spSaveFamiliaProducto — upsert idempotente de familia de producto espejo Handy por (iIdEmpresa, biIdHandy).
	/// </summary>
	public class spSaveFamiliaProducto
	{
		/// <summary>Parámetros del SP (nombres idénticos a los @parámetros SQL).</summary>
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSaveFamiliaProducto"; }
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
			public int iIdFamiliaProducto { get; set; }
		}
	}
}
