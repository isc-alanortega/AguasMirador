using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entidad Dapper para TAMIA.spGetClientesGaleria.
	/// </summary>
	public class spGetClientesGaleria
	{
		/// <summary>Parámetros de entrada del procedimiento.</summary>
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spGetClientesGaleria"; }
			public int iIdEmpresa { get; set; }
			public DateTime dtFechaInicio { get; set; }
			public DateTime dtFechaFin { get; set; }
			public string? vchBusqueda { get; set; }
			public int iIdVendedor { get; set; }
			public int iIdZona { get; set; }
			public int iDiaSemana { get; set; }
			public string? vchGiro { get; set; }
			public string? vchTendencia { get; set; }
			public string vchOrden { get; set; } = "VENTA_DESC";
			public int iOffset { get; set; }
			public int iPageSize { get; set; } = 24;
		}

		/// <summary>Fila tipada resultante (RESUMEN / FILTRO_* / CLIENTE).</summary>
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
			public string vchTelefono { get; set; } = string.Empty;
			public string vchDireccion { get; set; } = string.Empty;
			public string vchCiudad { get; set; } = string.Empty;
			public int iIdZona { get; set; }
			public string vchZona { get; set; } = string.Empty;
			public string vchGiro { get; set; } = string.Empty;
			public bool bTieneGiroManual { get; set; }
			public decimal dcLatitud { get; set; }
			public decimal dcLongitud { get; set; }
			public bool bTieneGps { get; set; }
			public int iIdVendedorTitular { get; set; }
			public string vchVendedorTitular { get; set; } = string.Empty;
			public bool bClienteCompartido { get; set; }
			public string vchDiasVisita { get; set; } = string.Empty;
			public int iMascaraDias { get; set; }
			public decimal mVentaPeriodo { get; set; }
			public decimal mVentaAnterior { get; set; }
			public decimal dcLitrosPeriodo { get; set; }
			public decimal dcUnidadesPeriodo { get; set; }
			public int iPedidosPeriodo { get; set; }
			public bool bTienePeriodoPrevio { get; set; }
			public decimal dcVariacionPct { get; set; }
			public string vchTendenciaClave { get; set; } = string.Empty;
			public string vchTendenciaEtiqueta { get; set; } = string.Empty;
			public DateTime dtUltimaCompra { get; set; }
			public decimal mUltimaCompra { get; set; }
			public int iDiasSinComprar { get; set; }
			public int iCicloRecompraDias { get; set; }
			public int iTotalFiltrado { get; set; }
			public int iTotalCatalogo { get; set; }
			public int iConteoCrecimiento { get; set; }
			public int iConteoEstables { get; set; }
			public int iConteoBajando { get; set; }
			public int iConteoRiesgo { get; set; }
			public int iConteoNuevos { get; set; }
			public int iConteoSinCompras { get; set; }
			public int iConteoSinGiro { get; set; }
		}
	}
}
