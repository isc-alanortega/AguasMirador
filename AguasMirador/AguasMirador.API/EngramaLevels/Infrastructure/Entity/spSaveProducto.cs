using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entity for TAIMA.spSaveProducto — upsert de Producto espejo Handy; resuelve categoría/familia por id Handy.
	/// </summary>
	public class spSaveProducto
	{
		/// <summary>Parámetros del SP (nombres idénticos a los @parámetros SQL).</summary>
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSaveProducto"; }
			public int iIdEmpresa { get; set; }
			public long biIdHandy { get; set; }
			public string vchCodigo { get; set; } = string.Empty;
			public string vchDescripcion { get; set; } = string.Empty;
			public int iIdCategoriaProducto { get; set; }
			public int iIdFamiliaProducto { get; set; }
			public long biIdHandyCat { get; set; }
			public long biIdHandyFam { get; set; }
			public bool bEnabled { get; set; } = true;
			public bool bDeleted { get; set; }
		}

		/// <summary>Resultado del SP (bResult/vchMessage + datos).</summary>
		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public int iIdProducto { get; set; }
		}
	}
}
