using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entity for TAMIA.spSaveMotivoDevolucion — upsert de motivo de devolución/merma espejo Handy (vchTipo: 'return' | 'ullage').
	/// </summary>
	public class spSaveMotivoDevolucion
	{
		/// <summary>Parámetros del SP (nombres idénticos a los @parámetros SQL).</summary>
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSaveMotivoDevolucion"; }
			public int iIdEmpresa { get; set; }
			public long biIdHandy { get; set; }
			public string vchDescripcion { get; set; } = string.Empty;
			public string vchTipo { get; set; } = "return";
			public bool bEnabled { get; set; } = true;
			public bool bDeleted { get; set; }
		}

		/// <summary>Resultado del SP (bResult/vchMessage + datos).</summary>
		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public int iIdMotivoDevolucion { get; set; }
		}
	}
}
