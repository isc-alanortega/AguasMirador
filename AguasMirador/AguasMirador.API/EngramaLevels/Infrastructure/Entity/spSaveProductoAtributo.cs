using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entity for TAIMA.spSaveProductoAtributo — upsert de sabor/presentación/litros por producto local.
	/// </summary>
	public class spSaveProductoAtributo
	{
		/// <summary>Parámetros del SP (nombres idénticos a los @parámetros SQL).</summary>
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSaveProductoAtributo"; }
			public int iIdEmpresa { get; set; }
			public int iIdProducto { get; set; }
			public string vchSabor { get; set; } = string.Empty;
			public string vchPresentacion { get; set; } = string.Empty;
			public decimal dcLitrosPorUnidad { get; set; }
			public bool bTemporada { get; set; }
		}

		/// <summary>Resultado del SP (bResult/vchMessage + datos).</summary>
		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public int iIdProductoAtributo { get; set; }
		}
	}
}
