namespace AguasMirador.Share.DtoModels.DashboardInteligencia
{
	/// <summary>
	/// Persistencia de análisis LLM + hallazgos TVP (<c>TAIMA.spSaveAnalisisIACache</c>).
	/// </summary>
	public class DtoSaveAnalisisIACache
	{
		public int iIdEmpresa { get; set; } = 1;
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

		/// <summary>
		/// Filas para TVP <c>TAIMA.DTIaHallazgo</c> (@Hallazgos). Nunca null en Domain.
		/// </summary>
		public IEnumerable<DTIaHallazgo> Hallazgos { get; set; } = new List<DTIaHallazgo>();
	}

	/// <summary>
	/// Espejo Share de <c>TAIMA.DTIaHallazgo</c> (mismas columnas que Infrastructure).
	/// </summary>
	public class DTIaHallazgo
	{
		public int iOrden { get; set; }
		public string vchSeccion { get; set; } = string.Empty;
		public string vchSeveridad { get; set; } = string.Empty;
		public string vchCategoria { get; set; } = string.Empty;
		public string vchTexto { get; set; } = string.Empty;
		public string vchEntidadTipo { get; set; } = string.Empty;
		public int iIdEntidad { get; set; }
	}
}
