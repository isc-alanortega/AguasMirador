namespace AguasMirador.Share.Objects.DistribuidoresRutas
{
	/// <summary>
	/// Fila tipada (PERFIL / PRODUCTO / RUTA_HABITUAL / JORNADA_REAL) devuelta por TAMIA.spGetDistribuidorPerfil.
	/// </summary>
	public class DistribuidorPerfilRow
	{
		public string vchTipoRegistro { get; set; } = string.Empty;
		public int iIdUsuario { get; set; }
		public int iIdProducto { get; set; }
		public int iIdZona { get; set; }
		public int iDiaSemana { get; set; }
		public string vchCodigo { get; set; } = string.Empty;
		public string vchNombre { get; set; } = string.Empty;
		public string vchRol { get; set; } = string.Empty;
		public string vchTelefono { get; set; } = string.Empty;
		public string vchSabor { get; set; } = string.Empty;
		public string vchPresentacion { get; set; } = string.Empty;
		public string vchZona { get; set; } = string.Empty;
		public string vchColorZona { get; set; } = "#F27A1A";
		public string vchDiaSemana { get; set; } = string.Empty;
		public string vchHorario { get; set; } = string.Empty;
		public DateTime dtFecha { get; set; }
		public decimal mVentaNeta { get; set; }
		public decimal mVentaAnterior { get; set; }
		public decimal dcVariacionPct { get; set; }
		public decimal dcLitros { get; set; }
		public decimal dcUnidades { get; set; }
		public decimal dcParticipacionPct { get; set; }
		public int iPedidos { get; set; }
		public decimal mTicketPromedio { get; set; }
		public int iVisitas { get; set; }
		public int iVisitasEfectivas { get; set; }
		public decimal dcEfectividadPct { get; set; }
		public int iClientesAsignados { get; set; }
		public int iClientesAtendidos { get; set; }
		public decimal dcCoberturaPct { get; set; }
		public int iClientesEnRiesgo { get; set; }
		public int iJornadas { get; set; }
		public decimal mMetaSemanal { get; set; }
	}
}
