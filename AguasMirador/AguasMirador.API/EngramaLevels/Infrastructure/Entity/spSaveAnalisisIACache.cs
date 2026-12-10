using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entity for TAMIA.spSaveAnalisisIACache — inserta análisis + TVP @Hallazgos.
	/// Repository: GetWithListAsync (1 fila Result) con schema TAMIA.
	/// </summary>
	public class spSaveAnalisisIACache
	{
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSaveAnalisisIACache"; }
			public int iIdEmpresa { get; set; }
			public string vchTipo { get; set; } = string.Empty;
			public string vchClaveCache { get; set; } = string.Empty;
			public string vchHashEntrada { get; set; } = string.Empty;
			public DateTime dtFechaInicio { get; set; }
			public DateTime dtFechaFin { get; set; }
			public int iIdRuta { get; set; }
			public int iIdVendedor { get; set; }
			public string vchProveedor { get; set; } = string.Empty;
			public string vchModelo { get; set; } = string.Empty;
			public int iTokensEntrada { get; set; }
			public int iTokensSalida { get; set; }
			public decimal mCostoEstimado { get; set; }
			public string nvchJsonEntrada { get; set; } = string.Empty;
			public string nvchJsonSalida { get; set; } = string.Empty;
			public string vchResumenCorto { get; set; } = string.Empty;
			public DateTime dtExpiracionUtc { get; set; }

			/// <summary>Maps to @Hallazgos TAMIA.DTIaHallazgo READONLY.</summary>
			public IEnumerable<DTIaHallazgo> Hallazgos { get; set; } = new List<DTIaHallazgo>();
		}

		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public long iIdAnalisisIACache { get; set; }
		}
	}
}
