using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entidad Dapper para TAMIA.spGetDistribuidorRutaItinerario (secuencia #1..#N y coordenadas GPS).
	/// </summary>
	public class spGetDistribuidorRutaItinerario
	{
		/// <summary>Parámetros de entrada del procedimiento.</summary>
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spGetDistribuidorRutaItinerario"; }
			public int iIdEmpresa { get; set; }
			public int iIdUsuario { get; set; }
			public int iIdZona { get; set; }
			public int iDiaSemana { get; set; }
			public DateTime? dtFechaJornada { get; set; }
		}

		/// <summary>Parada ordenada de la ruta.</summary>
		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public int iOrden { get; set; }
			public int iIdCliente { get; set; }
			public string vchCodigoCliente { get; set; } = string.Empty;
			public string vchCliente { get; set; } = string.Empty;
			public string vchEncargado { get; set; } = string.Empty;
			public string vchTelefono { get; set; } = string.Empty;
			public string vchGiro { get; set; } = string.Empty;
			public int iIdZona { get; set; }
			public string vchZona { get; set; } = string.Empty;
			public string vchColorZona { get; set; } = "#F27A1A";
			public string vchDireccion { get; set; } = string.Empty;
			public bool bTieneGps { get; set; }
			public decimal dcLatitud { get; set; }
			public decimal dcLongitud { get; set; }
			public string vchHorarioHabitual { get; set; } = string.Empty;
			public string vchFrecuencia { get; set; } = string.Empty;
			public DateTime dtUltimoPedido { get; set; }
			public decimal mUltimoPedido { get; set; }
			public int iIdUltimoPedido { get; set; }
			public int iDiasSinCompra { get; set; }
			public string vchEstadoCliente { get; set; } = string.Empty;
			public string vchResultadoVisita { get; set; } = string.Empty;
			public int iMinutosEstancia { get; set; }
		}
	}
}
