using Microsoft.AspNetCore.Mvc;

using AguasMirador.API.EngramaLevels.Domain.Interfaces;
using AguasMirador.API.Services.Handy;
using AguasMirador.Share.DtoModels.HandySync;

namespace AguasMirador.API.Controllers
{
	/// <summary>
	/// Endpoints de configuración y disparo manual de la sincronización Handy.
	/// Rutas: api/HandySync/Post…
	/// </summary>
	[ApiController]
	[Route("api/[controller]")]
	public class HandySyncController : ControllerBase
	{
		private readonly IHandySyncDomain domain;
		private readonly IHandySyncOrchestrator orchestrator;

		/// <summary>
		/// Inyecta el dominio de configuración y el orquestador de sincronización.
		/// </summary>
		public HandySyncController(IHandySyncDomain domain, IHandySyncOrchestrator orchestrator)
		{
			this.domain = domain;
			this.orchestrator = orchestrator;
		}

		/// <summary>
		/// Estado de la sincronización (token enmascarado, última sync, conteos). Route: api/HandySync/PostGetEstado.
		/// </summary>
		[HttpPost("PostGetEstado")]
		public async Task<IActionResult> PostGetEstado([FromBody] DtoGetHandySyncEstado postModel)
		{
			var result = await domain.GetEstado(postModel);
			if (result.IsSuccess)
			{
				return Ok(result);
			}

			return BadRequest(result);
		}

		/// <summary>
		/// Guarda la API key de Handy y ajustes de sync. Route: api/HandySync/PostSaveApiKey.
		/// </summary>
		[HttpPost("PostSaveApiKey")]
		public async Task<IActionResult> PostSaveApiKey([FromBody] DtoSaveHandyApiKey postModel)
		{
			var result = await domain.SaveApiKey(postModel);
			if (result.IsSuccess)
			{
				return Ok(result);
			}

			return BadRequest(result);
		}

		/// <summary>
		/// Dispara una sincronización inmediata. Route: api/HandySync/PostSyncNow.
		/// </summary>
		[HttpPost("PostSyncNow")]
		public async Task<IActionResult> PostSyncNow([FromBody] DtoSyncHandyNow postModel, CancellationToken ct)
		{
			var result = await orchestrator.SyncAsync(postModel, ct);
			if (result.IsSuccess)
			{
				return Ok(result);
			}

			return BadRequest(result);
		}
	}
}
