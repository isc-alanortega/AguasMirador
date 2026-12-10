using Microsoft.AspNetCore.Mvc;

using EngramaCoreStandar.Results;

using AguasMirador.API.EngramaLevels.Domain.Interfaces;
using AguasMirador.API.Services.Handy;
using AguasMirador.Share.DtoModels.HandySync;
using AguasMirador.Share.Objects.HandySync;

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
		private readonly HandySyncWorkQueue workQueue;

		/// <summary>
		/// Inyecta el dominio de configuración y la cola de sync en segundo plano.
		/// </summary>
		public HandySyncController(IHandySyncDomain domain, HandySyncWorkQueue workQueue)
		{
			this.domain = domain;
			this.workQueue = workQueue;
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
				// El PWA puede mostrar si el worker sigue ocupado
				if (result.Data is not null)
				{
					result.Data.bSyncEnCurso = workQueue.IsBusy;
				}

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
		/// Encola una sincronización en segundo plano (no se cancela si el browser hace timeout).
		/// Route: api/HandySync/PostSyncNow.
		/// </summary>
		[HttpPost("PostSyncNow")]
		public IActionResult PostSyncNow([FromBody] DtoSyncHandyNow postModel)
		{
			postModel ??= new DtoSyncHandyNow();
			if (postModel.iIdEmpresa <= 0)
			{
				postModel.iIdEmpresa = 1;
			}

			if (!workQueue.TryEnqueue(postModel))
			{
				var busy = Response<HandySyncResultado>.BadResult(
					"Ya hay una sincronización Handy en curso. Espera a que termine y consulta el estado.",
					new HandySyncResultado
					{
						vchMessage = "Sync en curso",
						dtFinUtc = DateTime.UtcNow
					});
				return BadRequest(busy);
			}

			var modo = postModel.bFullBackfill ? "inicial (backfill)" : "incremental";
			var ok = new Response<HandySyncResultado>
			{
				IsSuccess = true,
				Message = $"Sincronización {modo} iniciada en segundo plano. Puede tardar varios minutos; el progreso queda en cursores TAIMA. Pulsa actualizar estado o recarga el panel.",
				Data = new HandySyncResultado
				{
					vchMessage = $"Sync {modo} encolada",
					vchDetalle = "El worker de la API continúa aunque cierres esta pestaña. Usa PostGetEstado para ver conteos cuando avance.",
					dtFinUtc = DateTime.UtcNow
				}
			};

			return Ok(ok);
		}
	}
}
