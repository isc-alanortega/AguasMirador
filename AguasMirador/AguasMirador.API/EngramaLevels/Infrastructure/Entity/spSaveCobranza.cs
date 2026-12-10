using EngramaCoreStandar.Dapper.Interfaces;

namespace AguasMirador.API.EngramaLevels.Infrastructure.Entity
{
	/// <summary>
	/// Entity for TAIMA.spSaveCobranza — upsert de Cobranza espejo Handy; resuelve cliente/usuario.
	/// </summary>
	public class spSaveCobranza
	{
		/// <summary>Parámetros del SP (nombres idénticos a los @parámetros SQL).</summary>
		public class Request : SpRequest
		{
			public string StoredProcedure { get => "spSaveCobranza"; }
			public int iIdEmpresa { get; set; }
			public long biIdHandy { get; set; }
			public long biIdHandyCliente { get; set; }
			public string vchClienteCodigo { get; set; } = string.Empty;
			public long biIdHandyUsuario { get; set; }
			public string vchTipoPago { get; set; } = "cash";
			public decimal mMonto { get; set; }
			public string vchReferencia { get; set; } = string.Empty;
			public string vchComentario { get; set; } = string.Empty;
			public DateTime? dtRegistroUtc { get; set; }
			public bool bEnabled { get; set; } = true;
			public long biIdHandyEditadoDe { get; set; }
			public bool bDeleted { get; set; }
		}

		/// <summary>Resultado del SP (bResult/vchMessage + datos).</summary>
		public class Result : DbResult
		{
			public bool bResult { get; set; }
			public string vchMessage { get; set; } = string.Empty;
			public int iIdCobranza { get; set; }
		}
	}
}
