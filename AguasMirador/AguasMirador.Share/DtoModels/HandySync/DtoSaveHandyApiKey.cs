namespace AguasMirador.Share.DtoModels.HandySync
{
	/// <summary>
	/// Guarda la API key (Bearer) de Handy y los ajustes de sincronización
	/// (<c>HANDY_BEARER_TOKEN</c>, <c>HANDY_AUTO_SYNC</c>, <c>HANDY_BACKFILL_DAYS</c>).
	/// Ruta: api/HandySync/PostSaveApiKey.
	/// </summary>
	public class DtoSaveHandyApiKey
	{
		/// <summary>Empresa (seed = 1).</summary>
		public int iIdEmpresa { get; set; } = 1;

		/// <summary>Token Bearer de la API Handy (secreto; nunca se devuelve completo).</summary>
		public string vchApiKey { get; set; } = string.Empty;

		/// <summary>Sincronización automática habilitada.</summary>
		public bool bAutoSync { get; set; } = true;

		/// <summary>Días hacia atrás para la carga histórica inicial.</summary>
		public int iBackfillDias { get; set; } = 90;
	}
}
