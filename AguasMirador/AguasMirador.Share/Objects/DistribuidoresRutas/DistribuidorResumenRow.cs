namespace AguasMirador.Share.Objects.DistribuidoresRutas
{
	/// <summary>
	/// Fila resumen por distribuidor para el catálogo principal (TAMIA.spGetDistribuidoresResumen).
	/// </summary>
	public class DistribuidorResumenRow
	{
		public int iIdUsuario { get; set; }
		public long biIdHandy { get; set; }
		public string vchNombre { get; set; } = string.Empty;
		public string vchRol { get; set; } = string.Empty;
		public string vchTelefono { get; set; } = string.Empty;
		public bool bActivo { get; set; }
		public string vchZonas { get; set; } = string.Empty;
		public int iTotalZonas { get; set; }
		public int iRutasAsignadas { get; set; }
		public int iJornadasPeriodo { get; set; }
		public int iClientesAsignados { get; set; }
		public int iClientesVisitadosPeriodo { get; set; }
		public decimal dcCoberturaCarteraPct { get; set; }
		public decimal mVentaNeta { get; set; }
		public decimal mVentaAnterior { get; set; }
		public decimal dcVariacionVentaPct { get; set; }
		public decimal dcLitrosVendidos { get; set; }
		public decimal dcUnidadesVendidas { get; set; }
		public int iTotalPedidos { get; set; }
		public decimal mTicketPromedio { get; set; }
		public int iVisitasRealizadas { get; set; }
		public int iVisitasConVenta { get; set; }
		public decimal dcEfectividadVisitasPct { get; set; }
		public decimal mMetaSemanal { get; set; }
		public DateTime dtUltimaActividad { get; set; }
	}
}
