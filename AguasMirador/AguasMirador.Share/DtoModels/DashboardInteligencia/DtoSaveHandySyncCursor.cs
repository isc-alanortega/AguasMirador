namespace AguasMirador.Share.DtoModels.DashboardInteligencia
{
	/// <summary>
	/// Checkpoint de sincronización Handy (<c>TAIMA.spSaveHandySyncCursor</c>).
	/// </summary>
	public class DtoSaveHandySyncCursor
	{
		public int iIdEmpresa { get; set; } = 1;
		public string vchRecurso { get; set; } = string.Empty;
		public string vchFiltroFecha { get; set; } = "dateCreated";
		public DateTime dtCursorUtc { get; set; }
		public int iPagina { get; set; } = 1;
		public bool bBackfillCompleto { get; set; }
		public string vchHashEstado { get; set; } = string.Empty;
	}
}
