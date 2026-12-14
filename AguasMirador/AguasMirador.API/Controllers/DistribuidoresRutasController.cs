using Microsoft.AspNetCore.Mvc;

using AguasMirador.API.EngramaLevels.Domain.Interfaces;
using AguasMirador.Share.DtoModels.DistribuidoresRutas;

namespace AguasMirador.API.Controllers
{
	/// <summary>
	/// Endpoints Engrama para el módulo operativo "Distribuidores y Rutas".
	/// Rutas: api/DistribuidoresRutas/Post…
	/// </summary>
	[ApiController]
	[Route("api/[controller]")]
	public class DistribuidoresRutasController : ControllerBase
	{
		private readonly IDistribuidoresRutasDomain domain;

		/// <summary>
		/// Inyecta el dominio del módulo Distribuidores y Rutas.
		/// </summary>
		public DistribuidoresRutasController(IDistribuidoresRutasDomain domain)
		{
			this.domain = domain;
		}

		/// <summary>
		/// Directorio resumen de distribuidores activos y sus KPIs. Route: api/DistribuidoresRutas/PostGetResumen.
		/// </summary>
		[HttpPost("PostGetResumen")]
		public async Task<IActionResult> PostGetResumen([FromBody] DtoGetDistribuidoresResumen postModel)
		{
			var result = await domain.GetResumen(postModel);
			if (result.IsSuccess)
			{
				return Ok(result);
			}

			return BadRequest(result);
		}

		/// <summary>
		/// Perfil detallado del distribuidor, mix de SKUs/presentaciones y catálogo de rutas/jornadas. Route: api/DistribuidoresRutas/PostGetPerfil.
		/// </summary>
		[HttpPost("PostGetPerfil")]
		public async Task<IActionResult> PostGetPerfil([FromBody] DtoGetDistribuidorPerfil postModel)
		{
			var result = await domain.GetPerfil(postModel);
			if (result.IsSuccess)
			{
				return Ok(result);
			}

			return BadRequest(result);
		}

		/// <summary>
		/// Itinerario secuencial (#1..#N) y pines GPS de una ruta habitual o jornada real. Route: api/DistribuidoresRutas/PostGetItinerario.
		/// </summary>
		[HttpPost("PostGetItinerario")]
		public async Task<IActionResult> PostGetItinerario([FromBody] DtoGetDistribuidorRutaItinerario postModel)
		{
			var result = await domain.GetItinerario(postModel);
			if (result.IsSuccess)
			{
				return Ok(result);
			}

			return BadRequest(result);
		}

		/// <summary>
		/// Cartera completa de clientes asignados al distribuidor. Route: api/DistribuidoresRutas/PostGetCartera.
		/// </summary>
		[HttpPost("PostGetCartera")]
		public async Task<IActionResult> PostGetCartera([FromBody] DtoGetDistribuidorCartera postModel)
		{
			var result = await domain.GetCartera(postModel);
			if (result.IsSuccess)
			{
				return Ok(result);
			}

			return BadRequest(result);
		}
	}
}
