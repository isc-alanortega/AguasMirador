using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entity for TAMIA.spSaveUsuario — upsert de Usuario (vendedor/repartidor) espejo Handy.
	/// </summary>
	public class spSaveUsuario
	{
		/// <summary>Parámetros del SP (nombres idénticos a los @parámetros SQL).</summary>
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSaveUsuario"; }
			public int iIdEmpresa { get; set; }
			public long biIdHandy { get; set; }
			public string vchNombre { get; set; } = string.Empty;
			public string vchRol { get; set; } = string.Empty;
			public string vchTelefono { get; set; } = string.Empty;
			public bool bEnabled { get; set; } = true;
			public bool bDeleted { get; set; }
		}

		/// <summary>Resultado del SP (bResult/vchMessage + datos).</summary>
		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public int iIdUsuario { get; set; }
		}
	}
}
