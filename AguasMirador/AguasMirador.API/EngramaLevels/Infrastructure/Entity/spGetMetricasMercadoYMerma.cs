using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entity for TAIMA.spGetMetricasMercadoYMerma — sabores/presentaciones y giros.
	/// </summary>
	public class spGetMetricasMercadoYMerma
	{
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spGetMetricasMercadoYMerma"; }
			public int iIdEmpresa { get; set; }
			public DateTime dtFechaInicio { get; set; }
			public DateTime dtFechaFin { get; set; }
			public int iIdRuta { get; set; }
			public int iIdVendedor { get; set; }
		}

		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public string vchTipoRegistro { get; set; } = string.Empty;
			public string vchSabor { get; set; } = string.Empty;
			public string vchPresentacion { get; set; } = string.Empty;
			public string vchGiro { get; set; } = string.Empty;
			public decimal dcLitros { get; set; }
			public decimal mVenta { get; set; }
			public decimal mDevolucion { get; set; }
			public decimal mMerma { get; set; }
			public decimal dcPctMerma { get; set; }
			public decimal dcPctDevolucion { get; set; }
			public string vchTendencia { get; set; } = string.Empty;
		}
	}
}
