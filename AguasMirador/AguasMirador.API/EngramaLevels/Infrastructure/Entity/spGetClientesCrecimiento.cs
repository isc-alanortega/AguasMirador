using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entity for TAMIA.spGetClientesCrecimiento — pareto, riesgo, segmentos y cohortes.
	/// Repository: GetAllAsync con schema TAMIA.
	/// </summary>
	public class spGetClientesCrecimiento
	{
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spGetClientesCrecimiento"; }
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
			public string vchClave { get; set; } = string.Empty;
			public string vchEtiqueta { get; set; } = string.Empty;
			public string vchSegmento { get; set; } = string.Empty;
			public string vchZona { get; set; } = string.Empty;
			public string vchVendedor { get; set; } = string.Empty;
			public decimal mValor { get; set; }
			public decimal dcValor { get; set; }
			public decimal dcValorSecundario { get; set; }
			public int iEntero { get; set; }
			/// <summary>iIdCliente en filas PARETO/RIESGO (drill-down).</summary>
			public int iIdEntidad { get; set; }
			public string vchEstado { get; set; } = string.Empty;
			public string vchSubtitulo { get; set; } = string.Empty;
		}
	}
}
