using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entidad Dapper para TAMIA.spGetClienteExpediente.
	/// </summary>
	public class spGetClienteExpediente
	{
		/// <summary>Parámetros de entrada del procedimiento.</summary>
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spGetClienteExpediente"; }
			public int iIdEmpresa { get; set; }
			public int iIdCliente { get; set; }
			public DateTime dtFechaInicio { get; set; }
			public DateTime dtFechaFin { get; set; }
		}

		/// <summary>Fila tipada resultante (FICHA / DIA_SEMANA / MOTIVO_VISITA / GIRO_CATALOGO).</summary>
		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public string vchTipoRegistro { get; set; } = string.Empty;
			public int iIdCliente { get; set; }
			public long biIdHandy { get; set; }
			public string vchCodigo { get; set; } = string.Empty;
			public string vchNombre { get; set; } = string.Empty;
			public string vchContacto { get; set; } = string.Empty;
			public string vchComentariosHandy { get; set; } = string.Empty;
			public string vchTelefono { get; set; } = string.Empty;
			public string vchEmail { get; set; } = string.Empty;
			public string vchRfc { get; set; } = string.Empty;
			public string vchDireccion { get; set; } = string.Empty;
			public string vchColonia { get; set; } = string.Empty;
			public string vchCiudad { get; set; } = string.Empty;
			public string vchCodigoPostal { get; set; } = string.Empty;
			public int iIdZona { get; set; }
			public string vchZona { get; set; } = string.Empty;
			public string vchGiro { get; set; } = string.Empty;
			public bool bTieneGiroManual { get; set; }
			public decimal dcLatitud { get; set; }
			public decimal dcLongitud { get; set; }
			public bool bTieneGps { get; set; }
			public decimal mLimiteCredito { get; set; }
			public int iDiasCredito { get; set; }
			public decimal mSaldo { get; set; }
			public DateTime dtAltaEfectiva { get; set; }
			public int iIdVendedorTitular { get; set; }
			public string vchVendedorTitular { get; set; } = string.Empty;
			public bool bClienteCompartido { get; set; }
			public string vchOtrosVendedores { get; set; } = string.Empty;
			public string vchDiasVisita { get; set; } = string.Empty;
			public int iVisitasTotalesHist { get; set; }
			public int iVisitasConVentaHist { get; set; }
			public int iVisitasSinVentaHist { get; set; }
			public decimal dcEfectividadVisitasHistPct { get; set; }
			public DateTime dtUltimaVisita { get; set; }
			public int iDiasDesdeUltimaVisita { get; set; }
			public decimal mVentaPeriodo { get; set; }
			public decimal mVentaAnterior { get; set; }
			public bool bTienePeriodoPrevio { get; set; }
			public decimal dcVariacionPct { get; set; }
			public string vchTendenciaClave { get; set; } = string.Empty;
			public string vchTendenciaEtiqueta { get; set; } = string.Empty;
			public decimal dcLitrosPeriodo { get; set; }
			public decimal dcUnidadesPeriodo { get; set; }
			public int iPedidosPeriodo { get; set; }
			public decimal mTicketPromedio { get; set; }
			public DateTime dtPrimeraCompraHist { get; set; }
			public DateTime dtUltimaCompraHist { get; set; }
			public decimal mUltimaCompraHist { get; set; }
			public int iDiasSinComprar { get; set; }
			public int iCicloRecompraDias { get; set; }
			public decimal mVentaHistoricaTotal { get; set; }
			public decimal dcLitrosHistoricosTotal { get; set; }
			public int iPedidosHistoricosTotal { get; set; }
			public int iDiaSemana { get; set; }
			public string vchEtiqueta { get; set; } = string.Empty;
			public string vchSecundario { get; set; } = string.Empty;
			public int iConteo { get; set; }
			public int iConteoReciente { get; set; }
			public decimal dcPorcentaje { get; set; }
			public bool bFlag { get; set; }
		}
	}
}
