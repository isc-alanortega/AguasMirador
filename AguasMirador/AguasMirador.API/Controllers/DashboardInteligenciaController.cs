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
		/// Tab 4 — Clientes y crecimiento (KPI / PARETO / SEGMENTO / ZONA / RIESGO / COHORTE).
		/// </summary>
		[HttpPost("PostGetClientesCrecimiento")]
		public async Task<IActionResult> PostGetClientesCrecimiento([FromBody] DtoGetDashboardFiltro postModel)
		{
			var result = await domain.GetClientesCrecimiento(postModel);
			if (result.IsSuccess)
			{
				return Ok(result);
			}

			return BadRequest(result);
		}

		/// <summary>
		/// Drill-down sabor/presentación (unidades). Route: api/DashboardInteligencia/PostGetProductoDetalle.
		/// </summary>
		[HttpPost("PostGetProductoDetalle")]
		public async Task<IActionResult> PostGetProductoDetalle([FromBody] DtoGetProductoDetalle postModel)
		{
			var result = await domain.GetProductoDetalle(postModel);
			if (result.IsSuccess)
			{
				return Ok(result);
			}

			return BadRequest(result);
		}

		/// <summary>
		/// Drill-down ruta/vendedor. Route: api/DashboardInteligencia/PostGetRutaDetalle.
		/// </summary>
		[HttpPost("PostGetRutaDetalle")]
		public async Task<IActionResult> PostGetRutaDetalle([FromBody] DtoGetRutaDetalle postModel)
		{
			var result = await domain.GetRutaDetalle(postModel);
			if (result.IsSuccess)
			{
				return Ok(result);
			}

			return BadRequest(result);
		}

		/// <summary>
		/// Ticket de pedido. Route: api/DashboardInteligencia/PostGetPedidoTicket.
		/// </summary>
		[HttpPost("PostGetPedidoTicket")]
		public async Task<IActionResult> PostGetPedidoTicket([FromBody] DtoGetPedidoTicket postModel)
		{
			var result = await domain.GetPedidoTicket(postModel);
			if (result.IsSuccess)
			{
				return Ok(result);
			}

			return BadRequest(result);
		}

		/// <summary>
		/// Historial/promedio de cliente. Route: api/DashboardInteligencia/PostGetClienteDetalle.
		/// </summary>
		[HttpPost("PostGetClienteDetalle")]
		public async Task<IActionResult> PostGetClienteDetalle([FromBody] DtoGetClienteDetalle postModel)
		{
			var result = await domain.GetClienteDetalle(postModel);
			if (result.IsSuccess)
			{
				return Ok(result);
			}

			return BadRequest(result);
		}

		/// <summary>
		/// Clientes/visitas de un motivo sin venta. Route: api/DashboardInteligencia/PostGetMotivoSinVentaDetalle.
		/// </summary>
		[HttpPost("PostGetMotivoSinVentaDetalle")]
		public async Task<IActionResult> PostGetMotivoSinVentaDetalle([FromBody] DtoGetMotivoSinVentaDetalle postModel)
		{
			var result = await domain.GetMotivoSinVentaDetalle(postModel);
			if (result.IsSuccess)
			{
				return Ok(result);
			}

			return BadRequest(result);
		}

		/// <summary>
		/// Pareto paginado (20 en 20). Route: api/DashboardInteligencia/PostGetClientesPareto.
		/// </summary>
		[HttpPost("PostGetClientesPareto")]
		public async Task<IActionResult> PostGetClientesPareto([FromBody] DtoGetClientesPareto postModel)
		{
			var result = await domain.GetClientesPareto(postModel);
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
