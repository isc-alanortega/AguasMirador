using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entity for TAMIA.spSaveRuta — upsert de Ruta (jornada) espejo Handy; resuelve usuario por id Handy.
	/// </summary>
	public class spSaveRuta
	{
		/// <summary>Parámetros del SP (nombres idénticos a los @parámetros SQL).</summary>
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSaveRuta"; }
			public int iIdEmpresa { get; set; }
			public long biIdHandy { get; set; }
			public long biIdHandyUsuario { get; set; }
			public DateTime? dtFechaNegocio { get; set; }
			public DateTime? dtAperturaUtc { get; set; }
			public DateTime? dtTerminadaUsuarioUtc { get; set; }
			public DateTime? dtCierreUtc { get; set; }
			public bool bCerrada { get; set; }
			public bool bCancelada { get; set; }
			public bool bDeleted { get; set; }
		}

		/// <summary>Resultado del SP (bResult/vchMessage + datos).</summary>
		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public int iIdRuta { get; set; }
		}
	}
}
