namespace AguasMirador.Share.Objects.HandySync
{
	/// <summary>
	/// Confirmación tras guardar la API key de Handy (sin exponer el token completo).
	/// </summary>
	public class HandyApiKeyInfo
	{
		/// <summary>La API key quedó guardada.</summary>
		public bool bGuardado { get; set; }

		/// <summary>Token enmascarado (primeros 4 + **** + últimos 4).</summary>
		public string vchApiKeyMasked { get; set; } = string.Empty;

		/// <summary>Sincronización automática configurada.</summary>
		public bool bAutoSync { get; set; }
	}
}
