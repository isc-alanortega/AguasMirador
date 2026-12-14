using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entidad Dapper para TAMIA.spGetDistribuidoresResumen.
	/// </summary>
	public class spGetDistribuidoresResumen
	{
		/// <summary>Parámetros de entrada del procedimiento.</summary>
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spGetDistribuidoresResumen"; }
			public int iIdEmpresa { get; set; }
			public DateTime dtFechaInicio { get; set; }
			public DateTime dtFechaFin { get; set; }
		}

		/// <summary>Fila resultante por distribuidor.</summary>
		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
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
}
