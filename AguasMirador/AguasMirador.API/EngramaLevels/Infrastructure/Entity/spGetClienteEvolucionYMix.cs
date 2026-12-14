using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entidad Dapper para TAMIA.spGetClienteEvolucionYMix.
	/// </summary>
	public class spGetClienteEvolucionYMix
	{
		/// <summary>Parámetros de entrada del procedimiento.</summary>
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spGetClienteEvolucionYMix"; }
			public int iIdEmpresa { get; set; }
			public int iIdCliente { get; set; }
			public DateTime dtFechaInicio { get; set; }
			public DateTime dtFechaFin { get; set; }
			public string vchAgrupacion { get; set; } = "SEMANA";
			public bool bHistorico { get; set; }
		}

		/// <summary>Fila tipada resultante (KPI_PERIODO / SERIE / CAMBIO_PRODUCTO).</summary>
		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public string vchTipoRegistro { get; set; } = string.Empty;
			public DateTime dtFechaBucket { get; set; }
			public DateTime dtPrevInicio { get; set; }
			public DateTime dtPrevFin { get; set; }
			public string vchEtiqueta { get; set; } = string.Empty;
			public string vchSabor { get; set; } = string.Empty;
			public string vchPresentacion { get; set; } = string.Empty;
			public int iIdProducto { get; set; }
			public decimal mImporteActual { get; set; }
			public decimal mImportePrevio { get; set; }
			public decimal mDeltaImporte { get; set; }
			public decimal dcLitrosActual { get; set; }
			public decimal dcLitrosPrevio { get; set; }
			public decimal dcDeltaLitros { get; set; }
			public decimal dcUnidadesActual { get; set; }
			public decimal dcUnidadesPrevio { get; set; }
			public decimal dcDeltaUnidades { get; set; }
			public int iPedidosActual { get; set; }
			public int iPedidosPrevio { get; set; }
			public decimal mTicketPromedio { get; set; }
			public decimal dcLitrosPorPedido { get; set; }
			public decimal dcUnidadesPorPedido { get; set; }
			public bool bTienePeriodoPrevio { get; set; }
			public decimal dcVariacionPct { get; set; }
			public decimal dcParticipacionPct { get; set; }
			public string vchEstadoCambio { get; set; } = string.Empty;
			public string vchTendenciaEtiqueta { get; set; } = string.Empty;
			public int iCicloRecompraDias { get; set; }
			public int iDiasSinComprar { get; set; }
		}
	}
}
