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
				Message = $"Sincronización {modo} iniciada en segundo plano. Puede tardar varios minutos; el progreso queda en cursores TAMIA. Pulsa actualizar estado o recarga el panel.",
				Data = new HandySyncResultado
				{
					vchMessage = $"Sync {modo} encolada",
					vchDetalle = "El worker de la API continúa aunque cierres esta pestaña. Usa PostGetEstado para ver conteos cuando avance.",
					dtFinUtc = DateTime.UtcNow
				}
			};

			return Ok(ok);
		}

		/// <summary>
		/// Encola probe exhaustivo de TODOS los GET Handy v2.
		/// Route: api/HandySync/PostProbeAll.
		/// </summary>
		[HttpPost("PostProbeAll")]
		public IActionResult PostProbeAll([FromBody] DtoProbeHandyAll postModel)
		{
			postModel ??= new DtoProbeHandyAll();
			if (postModel.iIdEmpresa <= 0)
			{
				postModel.iIdEmpresa = 1;
			}

			if (!workQueue.TryEnqueueProbe(postModel))
			{
				var busy = Response<HandyProbeRunSummary>.BadResult(
					"Ya hay sync/probe Handy en curso. Espera a que termine.",
					new HandyProbeRunSummary());
				return BadRequest(busy);
			}

			var ok = new Response<HandyProbeRunSummary>
			{
				IsSuccess = true,
				Message = $"Probe de {HandyEndpointCatalog.All.Count} endpoints GET iniciado en segundo plano. Al terminar se escribe docs/agentes/handy-probe-matriz.md.",
				Data = new HandyProbeRunSummary()
			};
			return Ok(ok);
		}

		/// <summary>
		/// Lee el último run de probe + resultados. Route: api/HandySync/PostGetProbeLast.
		/// </summary>
		[HttpPost("PostGetProbeLast")]
		public async Task<IActionResult> PostGetProbeLast([FromBody] DtoProbeHandyAll postModel)
		{
			postModel ??= new DtoProbeHandyAll();
			var empresa = postModel.iIdEmpresa <= 0 ? 1 : postModel.iIdEmpresa;
			var repo = HttpContext.RequestServices.GetRequiredService<EngramaLevels.Infrastructure.Interfaces.IHandySyncRepository>();
			var rows = (await repo.spGetHandyProbeLastRun(new EngramaLevels.Infrastructure.Entity.spGetHandyProbeLastRun.Request
			{
				iIdEmpresa = empresa
			})).ToList();

			var estado = new HandyProbeEstado { bProbeEnCurso = workQueue.IsBusy };
			var run = rows.FirstOrDefault(r => r.vchTipoRegistro == "RUN");
			if (run is not null)
			{
				estado.iIdHandyProbeRun = run.iIdHandyProbeRun;
				estado.dtInicioUtc = run.dtInicioUtc;
				estado.dtFinUtc = run.dtFinUtc;
				estado.vchEstado = run.vchEstado;
				estado.vchMessage = run.vchMessageRun;
				estado.iEndpointsOk = run.iEndpointsOk;
				estado.iEndpointsConDatos = run.iEndpointsConDatos;
				estado.iEndpointsError = run.iEndpointsError;
			}

			foreach (var r in rows.Where(x => x.vchTipoRegistro == "RESULT"))
			{
				estado.Resultados.Add(new HandyProbeEndpointRow
				{
					vchGrupo = r.vchGrupo,
					vchEndpoint = r.vchEndpoint,
					iHttpStatus = r.iHttpStatus,
					iFilas = r.iFilas,
					bTieneDatos = r.bTieneDatos,
					vchCamposPoblados = r.vchCamposPoblados,
					vchError = r.vchError
				});
			}

			var response = new Response<HandyProbeEstado>
			{
				IsSuccess = true,
				Message = estado.iIdHandyProbeRun > 0 ? "Último probe" : "Sin probes aún",
				Data = estado
			};
			return Ok(response);
		}
	}
}
