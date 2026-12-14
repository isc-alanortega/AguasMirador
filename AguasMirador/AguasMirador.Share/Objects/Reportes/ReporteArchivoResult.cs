namespace AguasMirador.Share.Objects.Reportes
{
	/// <summary>
	/// Resultado de generación de un reporte ejecutivo (PDF o Excel) listo para descarga en el navegador.
	/// </summary>
	public class ReporteArchivoResult
	{
		/// <summary>Nombre sugerido del archivo con extensión (.pdf o .xlsx).</summary>
		public string vchNombreArchivo { get; set; } = string.Empty;

		/// <summary>MIME type oficial del archivo generado.</summary>
		public string vchContentType { get; set; } = string.Empty;

		/// <summary>Contenido binario codificado en Base64 para descarga directa en WASM.</summary>
		public string vchBase64 { get; set; } = string.Empty;
	}
}
