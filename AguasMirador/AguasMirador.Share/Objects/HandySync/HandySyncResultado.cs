namespace AguasMirador.Share.Objects.HandySync
{
	/// <summary>
	/// Resultado de una sincronización Handy. El éxito/fracaso global viaja en
	/// <c>Response&lt;HandySyncResultado&gt;</c> (equivalente a bResult).
	/// </summary>
	public class HandySyncResultado
	{
		/// <summary>Mensaje resumen de la ejecución.</summary>
		public string vchMessage { get; set; } = string.Empty;

		/// <summary>Recursos sincronizados sin error.</summary>
		public int iRecursosOk { get; set; }

		/// <summary>Recursos que fallaron.</summary>
		public int iRecursosError { get; set; }

		/// <summary>Fin de la ejecución (UTC).</summary>
		public DateTime dtFinUtc { get; set; }

		/// <summary>Detalle por recurso (texto libre).</summary>
		public string vchDetalle { get; set; } = string.Empty;
	}
}
