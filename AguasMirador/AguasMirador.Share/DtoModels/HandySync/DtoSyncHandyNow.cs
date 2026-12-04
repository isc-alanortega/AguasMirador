namespace AguasMirador.Share.DtoModels.HandySync
{
	/// <summary>
	/// Dispara una sincronización Handy inmediata. Ruta: api/HandySync/PostSyncNow.
	/// </summary>
	public class DtoSyncHandyNow
	{
		/// <summary>Empresa (seed = 1).</summary>
		public int iIdEmpresa { get; set; } = 1;

		/// <summary>true = forzar re-sync de maestros y ventas desde la ventana de backfill.</summary>
		public bool bFullBackfill { get; set; }
	}
}
