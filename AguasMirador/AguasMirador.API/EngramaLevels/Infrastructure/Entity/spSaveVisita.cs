using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entity for TAMIA.spSaveVisita — upsert de Visita (check-in) espejo Handy; resuelve cliente/usuario/ruta/resultado.
	/// </summary>
	public class spSaveVisita
	{
		/// <summary>Parámetros del SP (nombres idénticos a los @parámetros SQL).</summary>
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSaveVisita"; }
			public int iIdEmpresa { get; set; }
			public long biIdHandy { get; set; }
			public long biIdHandyCliente { get; set; }
			public string vchClienteCodigo { get; set; } = string.Empty;
			public long biIdHandyUsuario { get; set; }
			public long biIdHandyRuta { get; set; }
			public long biIdHandyResultado { get; set; }
			public string vchCodigoResultado { get; set; } = string.Empty;
			public DateTime? dtInicioUtc { get; set; }
			public DateTime? dtFinUtc { get; set; }
			public decimal dcLatitud { get; set; }
			public decimal dcLongitud { get; set; }
			public bool bDentroGeocerca { get; set; }
			public decimal dcDistanciaClienteM { get; set; }
			public int iMinutosDuracion { get; set; }
			public bool bDeleted { get; set; }
		}

		/// <summary>Resultado del SP (bResult/vchMessage + datos).</summary>
		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public int iIdVisita { get; set; }
		}
	}
}
