using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entidad Dapper para TAMIA.spSaveClienteGiro.
	/// </summary>
	public class spSaveClienteGiro
	{
		/// <summary>Parámetros de entrada del procedimiento.</summary>
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSaveClienteGiro"; }
			public int iIdEmpresa { get; set; }
			public int iIdCliente { get; set; }
			public string vchGiro { get; set; } = string.Empty;
			public string vchCanal { get; set; } = "HORECA";
		}

		/// <summary>Resultado de actualización del giro comercial del cliente.</summary>
		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public int iIdCliente { get; set; }
			public string vchGiro { get; set; } = string.Empty;
			public bool bTieneGiroManual { get; set; }
		}
	}
}
