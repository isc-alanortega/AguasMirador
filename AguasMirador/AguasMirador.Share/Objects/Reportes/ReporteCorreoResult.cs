namespace AguasMirador.Share.Objects.Reportes
{
	/// <summary>
	/// Respuesta de envío o validación de preparación de correo electrónico con reportes adjuntos.
	/// </summary>
	public class ReporteCorreoResult
	{
		/// <summary>Indica si el servidor SMTP ya se encuentra configurado y activo.</summary>
		public bool bSmtpConfigurado { get; set; }

		/// <summary>Indica si el correo fue despachado exitosamente.</summary>
		public bool bEnviado { get; set; }

		/// <summary>Detalle informativo para mostrar al usuario.</summary>
		public string vchDetalle { get; set; } = string.Empty;
	}
}
