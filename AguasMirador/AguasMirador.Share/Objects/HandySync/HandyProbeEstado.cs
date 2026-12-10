namespace AguasMirador.Share.Objects.HandySync
{
	/// <summary>Estado del último probe Handy (run + resumen).</summary>
	public class HandyProbeEstado
	{
		public long iIdHandyProbeRun { get; set; }
		public DateTime? dtInicioUtc { get; set; }
		public DateTime? dtFinUtc { get; set; }
		public string vchEstado { get; set; } = string.Empty;
		public string vchMessage { get; set; } = string.Empty;
		public int iEndpointsOk { get; set; }
		public int iEndpointsConDatos { get; set; }
		public int iEndpointsError { get; set; }
		public bool bProbeEnCurso { get; set; }
		public IList<HandyProbeEndpointRow> Resultados { get; set; } = new List<HandyProbeEndpointRow>();
	}

	/// <summary>Fila de resultado por endpoint.</summary>
	public class HandyProbeEndpointRow
	{
		public string vchGrupo { get; set; } = string.Empty;
		public string vchEndpoint { get; set; } = string.Empty;
		public int iHttpStatus { get; set; }
		public int iFilas { get; set; }
		public bool bTieneDatos { get; set; }
		public string vchCamposPoblados { get; set; } = string.Empty;
		public string vchError { get; set; } = string.Empty;
	}
}
