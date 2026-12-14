namespace AguasMirador.Share.Objects.Clientes
{
	/// <summary>
	/// Fila tipada (RESUMEN / FILTRO_VENDEDOR / FILTRO_ZONA / FILTRO_GIRO / CLIENTE) devuelta por TAMIA.spGetClientesGaleria.
	/// </summary>
	public class ClienteGaleriaRow
	{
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
