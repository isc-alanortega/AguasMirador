using System.Net;
using System.Net.Mail;

using AguasMirador.Share.Objects.Reportes;

namespace AguasMirador.API.Services.Reportes
{
	/// <summary>
	/// Contrato de envío de reportes ejecutivos por correo electrónico con adjuntos PDF y/o Excel.
	/// </summary>
	public interface IReporteEmailService
	{
		/// <summary>Envía los archivos generados por correo si SMTP está configurado; en caso contrario informa preparación lista.</summary>
		Task<ReporteCorreoResult> EnviarReporteAsync(
			string destinatarios,
			string asunto,
			string mensajeUsuario,
			IReadOnlyList<ReporteArchivoResult> adjuntos);
	}

	/// <summary>
	/// Servicio SMTP preparado para envío de reportes ejecutivos El Mirador®.
	/// Lee credenciales desde configuración (<c>ReportesSmtp:Host</c>, <c>Port</c>, <c>User</c>, <c>Password</c>, <c>FromEmail</c>).
	/// </summary>
	public class SmtpReporteEmailService : IReporteEmailService
	{
		private readonly IConfiguration _configuration;

		/// <summary>Inicializa el servicio de correo con IConfiguration.</summary>
		public SmtpReporteEmailService(IConfiguration configuration)
		{
			_configuration = configuration;
		}

		/// <inheritdoc />
		public async Task<ReporteCorreoResult> EnviarReporteAsync(
			string destinatarios,
			string asunto,
			string mensajeUsuario,
			IReadOnlyList<ReporteArchivoResult> adjuntos)
		{
			var host = _configuration["ReportesSmtp:Host"]?.Trim() ?? string.Empty;
			var user = _configuration["ReportesSmtp:User"]?.Trim() ?? string.Empty;
			var password = _configuration["ReportesSmtp:Password"] ?? string.Empty;
			var fromEmail = _configuration["ReportesSmtp:FromEmail"]?.Trim();
			var fromName = _configuration["ReportesSmtp:FromName"]?.Trim() ?? "Aguas Frescas El Mirador® · Reportes";
			var port = int.TryParse(_configuration["ReportesSmtp:Port"], out var p) && p > 0 ? p : 587;
			var enableSsl = !bool.TryParse(_configuration["ReportesSmtp:EnableSsl"], out var ssl) || ssl;

			if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(user))
			{
				return new ReporteCorreoResult
				{
					bSmtpConfigurado = false,
					bEnviado = false,
					vchDetalle =
						$"El reporte ({string.Join(" + ", adjuntos.Select(a => a.vchNombreArchivo))}) se generó y validó correctamente. " +
						"El módulo de correo está preparado: para activar el despacho real solo agrega la sección 'ReportesSmtp' (Host, Port, User, Password) en appsettings o variables de entorno."
				};
			}

			var emails = (destinatarios ?? string.Empty)
				.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
				.ToList();

			if (emails.Count == 0)
			{
				return new ReporteCorreoResult
				{
					bSmtpConfigurado = true,
					bEnviado = false,
					vchDetalle = "Indica al menos un correo electrónico destinatario válido."
				};
			}

			using var mail = new MailMessage
			{
				From = new MailAddress(string.IsNullOrWhiteSpace(fromEmail) ? user : fromEmail, fromName),
				Subject = string.IsNullOrWhiteSpace(asunto) ? "Reporte Ejecutivo — Aguas Frescas El Mirador®" : asunto.Trim(),
				IsBodyHtml = true,
				Body = ConstruirCuerpoHtml(asunto, mensajeUsuario, adjuntos)
			};

			foreach (var address in emails)
			{
				mail.To.Add(address);
			}

			var streams = new List<MemoryStream>();
			try
			{
				foreach (var adj in adjuntos)
				{
					var bytes = Convert.FromBase64String(adj.vchBase64);
					var ms = new MemoryStream(bytes);
					streams.Add(ms);
					mail.Attachments.Add(new Attachment(ms, adj.vchNombreArchivo, adj.vchContentType));
				}

				using var smtp = new SmtpClient(host, port)
				{
					EnableSsl = enableSsl,
					Credentials = new NetworkCredential(user, password)
				};

				await smtp.SendMailAsync(mail);

				return new ReporteCorreoResult
				{
					bSmtpConfigurado = true,
					bEnviado = true,
					vchDetalle = $"Reporte enviado exitosamente a: {string.Join(", ", emails)}."
				};
			}
			finally
			{
				foreach (var ms in streams)
				{
					ms.Dispose();
				}
			}
		}

		private static string ConstruirCuerpoHtml(string asunto, string mensajeUsuario, IReadOnlyList<ReporteArchivoResult> adjuntos)
		{
			var nota = string.IsNullOrWhiteSpace(mensajeUsuario)
				? "Adjunto encontrarás el reporte ejecutivo generado desde la plataforma administrativa de Aguas Frescas El Mirador®."
				: WebUtility.HtmlEncode(mensajeUsuario).Replace("\n", "<br/>");

			var lista = string.Join("", adjuntos.Select(a =>
				$"<li style='margin-bottom:4px;'><strong>{WebUtility.HtmlEncode(a.vchNombreArchivo)}</strong></li>"));

			return $@"
<div style='font-family:Segoe UI,Arial,sans-serif;max-width:620px;margin:0 auto;border:1px solid #E6DFD5;border-radius:16px;overflow:hidden;background:#FFFDF9;'>
  <div style='background:#121212;padding:18px 24px;border-bottom:4px solid #F27A1A;'>
    <div style='color:#F27A1A;font-size:11px;font-weight:700;letter-spacing:1.2px;'>AGUAS FRESCAS EL MIRADOR® · SANTIAGO PAPASQUIARO</div>
    <div style='color:#FFFFFF;font-size:18px;font-weight:800;margin-top:4px;'>{WebUtility.HtmlEncode(asunto)}</div>
  </div>
  <div style='padding:22px 24px;color:#121212;font-size:14px;line-height:1.6;'>
    <p style='margin-top:0;'>{nota}</p>
    <div style='background:#FFF3E6;border:1px solid #F27A1A;border-radius:12px;padding:12px 16px;margin:16px 0;'>
      <div style='font-size:11px;font-weight:700;color:#C45500;margin-bottom:6px;'>ARCHIVOS ADJUNTOS</div>
      <ul style='margin:0;padding-left:18px;'>{lista}</ul>
    </div>
    <p style='font-size:12px;color:#5C5C5C;margin-bottom:0;'>Generado el {DateTime.Now:dd/MM/yyyy HH:mm} · Backoffice Comercial El Mirador®.</p>
  </div>
</div>";
		}
	}
}
