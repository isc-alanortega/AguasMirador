using Microsoft.AspNetCore.Mvc;

using AguasMirador.API.EngramaLevels.Domain.Interfaces;
using AguasMirador.Share.DtoModels.Reportes;

namespace AguasMirador.API.Controllers
{
	/// <summary>
	/// Endpoints Engrama para exportación de reportes ejecutivos (PDF y Excel) y envío por correo.
	/// Rutas: api/Reportes/Post…
	/// </summary>
	[ApiController]
	[Route("api/[controller]")]
	public class ReportesController : ControllerBase
	{
		private readonly IReportesDomain _domain;

		/// <summary>Inyecta el dominio orquestador de reportes.</summary>
		public ReportesController(IReportesDomain domain)
		{
			_domain = domain;
		}

		/// <summary>
		/// Genera un reporte ejecutivo en formato PDF o Excel (.xlsx) codificado en Base64.
		/// Route: api/Reportes/PostGenerar.
		/// </summary>
		[HttpPost("PostGenerar")]
		public async Task<IActionResult> PostGenerar([FromBody] DtoGenerarReporte postModel)
		{
			var result = await _domain.GenerarReporte(postModel);
			if (result.IsSuccess)
			{
				return Ok(result);
			}

			return BadRequest(result);
		}

		/// <summary>
		/// Genera y envía un reporte ejecutivo por correo electrónico adjuntando PDF, Excel o ambos.
		/// Route: api/Reportes/PostEnviarCorreo.
		/// </summary>
		[HttpPost("PostEnviarCorreo")]
		public async Task<IActionResult> PostEnviarCorreo([FromBody] DtoEnviarReporteCorreo postModel)
		{
			var result = await _domain.EnviarCorreo(postModel);
			if (result.IsSuccess)
			{
				return Ok(result);
			}

			return BadRequest(result);
		}
	}
}
