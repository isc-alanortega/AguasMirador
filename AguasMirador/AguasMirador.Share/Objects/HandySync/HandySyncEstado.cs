namespace AguasMirador.Share.Objects.HandySync
{
	/// <summary>
	/// Estado de la sincronización Handy (config + última ejecución + conteos del espejo TAIMA).
	/// Origen: <c>TAIMA.spGetHandySyncEstado</c>.
	/// </summary>
	public class HandySyncEstado
	{
		/// <summary>Existe un token Bearer guardado.</summary>
		public bool bTieneToken { get; set; }

		/// <summary>Sincronización automática habilitada.</summary>
		public bool bAutoSync { get; set; }

		/// <summary>Días de carga histórica configurados.</summary>
		public int iBackfillDias { get; set; }

		/// <summary>Última sincronización (UTC); 1900-01-01 = nunca.</summary>
		public DateTime dtUltimaSyncUtc { get; set; }

		/// <summary>Último recurso sincronizado.</summary>
		public string vchUltimoRecurso { get; set; } = string.Empty;

		/// <summary>Mensaje de la última ejecución.</summary>
		public string vchUltimoMensaje { get; set; } = string.Empty;

		/// <summary>Pedidos espejados.</summary>
		public int iPedidos { get; set; }

		/// <summary>Clientes espejados.</summary>
		public int iClientes { get; set; }

		/// <summary>Productos espejados.</summary>
		public int iProductos { get; set; }

		/// <summary>Usuarios espejados.</summary>
		public int iUsuarios { get; set; }

		/// <summary>Cobranzas espejadas.</summary>
		public int iCobranzas { get; set; }

		/// <summary>Visitas espejadas.</summary>
		public int iVisitas { get; set; }

		/// <summary>Token enmascarado (primeros 4 + **** + últimos 4); vacío si no hay token.</summary>
		public string? vchApiKeyMasked { get; set; }

		/// <summary>
		/// True si el worker de la API tiene una sync encolada o en ejecución (no viene del SP; lo pone el controller).
		/// </summary>
		public bool bSyncEnCurso { get; set; }
	}
}
