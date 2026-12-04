using Microsoft.AspNetCore.Mvc;

using AguasMirador.API.EngramaLevels.Domain.Interfaces;
using AguasMirador.Share.DtoModels.DashboardInteligencia;

namespace AguasMirador.API.Controllers
{
	/// <summary>
	/// Endpoints Engrama del Dashboard Administrativo, caché IA y cursor Handy.
	/// Rutas: api/DashboardInteligencia/Post…
	/// </summary>
	[ApiController]
	[Route("api/[controller]")]
	public class DashboardInteligenciaController : ControllerBase
	{
		private readonly IDashboardInteligenciaDomain domain;

		/// <summary>
		/// Inyecta el dominio del módulo Dashboard Inteligencia.
		/// </summary>
		public DashboardInteligenciaController(IDashboardInteligenciaDomain domain)
		{
			this.domain = domain;
		}

		/// <summary>
		/// Tab 1 — Estado General (KPI / SERIE / RUTA / ALERTA).
		/// </summary>
		[HttpPost("PostGetEstadoGeneral")]
		public async Task<IActionResult> PostGetEstadoGeneral([FromBody] DtoGetDashboardFiltro postModel)
		{
			var result = await domain.GetEstadoGeneral(postModel);
			if (result.IsSuccess)
			{
				return Ok(result);
			}

			return BadRequest(result);
		}

		/// <summary>
		/// Tab 2 — Métricas de mercado y merma (SABOR / GIRO).
		/// </summary>
		[HttpPost("PostGetMetricasMercado")]
		public async Task<IActionResult> PostGetMetricasMercado([FromBody] DtoGetDashboardFiltro postModel)
		{
			var result = await domain.GetMetricasMercado(postModel);
			if (result.IsSuccess)
			{
				return Ok(result);
			}

			return BadRequest(result);
		}

		/// <summary>
		/// Tab 3 — Desempeño de vendedores/rutas (VENDEDOR / MOTIVO).
		/// </summary>
		[HttpPost("PostGetDesempeno")]
		public async Task<IActionResult> PostGetDesempeno([FromBody] DtoGetDashboardFiltro postModel)
		{
			var result = await domain.GetDesempeno(postModel);
			if (result.IsSuccess)
			{
				return Ok(result);
			}

			return BadRequest(result);
		}

		/// <summary>
		/// Copiloto MCP — resumen operativo de mediodía.
		/// </summary>
		[HttpPost("PostGetResumenOperativo")]
		public async Task<IActionResult> PostGetResumenOperativo([FromBody] DtoGetResumenOperativo postModel)
		{
			var result = await domain.GetResumenOperativo(postModel);
			if (result.IsSuccess)
			{
				return Ok(result);
			}

			return BadRequest(result);
		}

		/// <summary>
		/// Lee caché IA vigente por clave/hash.
		/// </summary>
		[HttpPost("PostGetAnalisisIACache")]
		public async Task<IActionResult> PostGetAnalisisIACache([FromBody] DtoGetAnalisisIACache postModel)
		{
			var result = await domain.GetAnalisisIACache(postModel);
			if (result.IsSuccess)
			{
				return Ok(result);
			}

			return BadRequest(result);
		}

		/// <summary>
		/// Guarda análisis LLM + hallazgos (TVP DTIaHallazgo).
		/// </summary>
		[HttpPost("PostSaveAnalisisIACache")]
		public async Task<IActionResult> PostSaveAnalisisIACache([FromBody] DtoSaveAnalisisIACache postModel)
		{
			var result = await domain.SaveAnalisisIACache(postModel);
			if (result.IsSuccess)
			{
				return Ok(result);
			}

			return BadRequest(result);
		}

		/// <summary>
		/// Upsert del checkpoint de sincronización Handy (Worker).
		/// </summary>
		[HttpPost("PostSaveHandySyncCursor")]
		public async Task<IActionResult> PostSaveHandySyncCursor([FromBody] DtoSaveHandySyncCursor postModel)
		{
			var result = await domain.SaveHandySyncCursor(postModel);
			if (result.IsSuccess)
			{
				return Ok(result);
			}

			return BadRequest(result);
		}
	}
}
