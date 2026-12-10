namespace AguasMirador.Share.DtoModels.DashboardInteligencia
{
	/// <summary>
	/// Lectura de caché IA vigente (<c>TAMIA.spGetAnalisisIACache</c>).
	/// </summary>
	public class DtoGetAnalisisIACache
	{
		public int iIdEmpresa { get; set; } = 1;

		/// <summary>Clave lógica de contexto (tab + filtros).</summary>
		public string vchClaveCache { get; set; } = string.Empty;

		/// <summary>Hash del payload de entrada; vacío = ignora hash.</summary>
		public string vchHashEntrada { get; set; } = string.Empty;

		/// <summary>Tipo de análisis; vacío = cualquiera vigente.</summary>
		public string vchTipo { get; set; } = string.Empty;
	}
}
