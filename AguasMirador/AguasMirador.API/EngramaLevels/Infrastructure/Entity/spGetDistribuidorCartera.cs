using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entidad Dapper para TAMIA.spGetDistribuidorCartera.
	/// </summary>
	public class spGetDistribuidorCartera
	{
		/// <summary>Parámetros de entrada del procedimiento.</summary>
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spGetDistribuidorCartera"; }
			public int iIdEmpresa { get; set; }
			public int iIdUsuario { get; set; }
			public DateTime dtFechaInicio { get; set; }
			public DateTime dtFechaFin { get; set; }
			public int iIdZona { get; set; }
			public string? vchBusqueda { get; set; }
		}

		/// <summary>Cliente perteneciente a la cartera del distribuidor.</summary>
		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public int iIdCliente { get; set; }
			public string vchCodigo { get; set; } = string.Empty;
			public string vchCliente { get; set; } = string.Empty;
			public string vchEncargado { get; set; } = string.Empty;
			public string vchTelefono { get; set; } = string.Empty;
			public string vchDireccion { get; set; } = string.Empty;
			public int iIdZona { get; set; }
			public string vchZona { get; set; } = string.Empty;
			public string vchColorZona { get; set; } = "#F27A1A";
			public string vchDiasHabituales { get; set; } = string.Empty;
			public string vchGiro { get; set; } = string.Empty;
			public decimal mTotalCompradoPeriodo { get; set; }
			public decimal dcLitrosPeriodo { get; set; }
			public decimal dcUnidadesPeriodo { get; set; }
			public int iPedidosPeriodo { get; set; }
			public DateTime dtUltimaCompra { get; set; }
			public decimal mUltimoPedido { get; set; }
			public int iIdUltimoPedido { get; set; }
			public int iDiasSinCompra { get; set; }
			public string vchEstadoCliente { get; set; } = string.Empty;
			public bool bTieneGps { get; set; }
			public decimal dcLatitud { get; set; }
			public decimal dcLongitud { get; set; }
			public bool bCompartido { get; set; }
		}
	}
}
