namespace AguasMirador.Share.Objects.DashboardInteligencia
{
	/// <summary>
	/// Identificador del cursor Handy tras <c>spSaveHandySyncCursor</c>.
	/// </summary>
	public class HandySyncCursor
	{
		public int iIdSyncCursor { get; set; }
		public int iIdEmpresa { get; set; }
		public string vchRecurso { get; set; } = string.Empty;
	}
}
