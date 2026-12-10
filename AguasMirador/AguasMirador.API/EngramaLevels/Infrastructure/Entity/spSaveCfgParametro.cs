using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entity for TAIMA.spSaveCfgParametro — upsert de un parámetro de configuración por (iIdEmpresa, vchClave).
	/// </summary>
	public class spSaveCfgParametro
	{
		/// <summary>Parámetros del SP (nombres idénticos a los @parámetros SQL).</summary>
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSaveCfgParametro"; }
			public int iIdEmpresa { get; set; }
			public string vchClave { get; set; } = string.Empty;
			public string vchValor { get; set; } = string.Empty;
			public string vchDescripcion { get; set; } = string.Empty;
		}

		/// <summary>Resultado del SP (bResult/vchMessage + datos).</summary>
		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public int iIdCfgParametro { get; set; }
		}
	}
}
