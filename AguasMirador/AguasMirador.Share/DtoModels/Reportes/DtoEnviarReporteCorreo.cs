namespace AguasMirador.Share.DtoModels.Reportes
{
	/// <summary>
	/// Solicitud para enviar por correo electrónico un reporte ejecutivo adjuntando PDF, Excel o ambos.
	/// </summary>
	public class DtoEnviarReporteCorreo
	{
		/// <summary>Configuración y filtros del reporte a generar y adjuntar.</summary>
		public DtoGenerarReporte Reporte { get; set; } = new();

		/// <summary>Uno o varios correos destinatarios separados por coma o punto y coma.</summary>
		public string vchDestinatarios { get; set; } = string.Empty;

		/// <summary>Asunto del correo electrónico.</summary>
		public string vchAsunto { get; set; } = string.Empty;

		/// <summary>Mensaje opcional en el cuerpo del correo.</summary>
		public string vchMensaje { get; set; } = string.Empty;

		/// <summary>Formato de adjunto: 'PDF', 'EXCEL' o 'AMBOS'.</summary>
		public string vchAdjuntoFormato { get; set; } = "AMBOS";
	}
}
