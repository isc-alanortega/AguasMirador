using Microsoft.AspNetCore.Mvc;

using AguasMirador.API.EngramaLevels.Domain.Interfaces;
using AguasMirador.Share.DtoModels.Clientes;

namespace AguasMirador.API.Controllers
{
	/// <summary>
	/// Endpoints Engrama para el módulo "Clientes" (Galería y Expediente Comercial).
	/// Rutas: api/Clientes/Post…
	/// </summary>
	[ApiController]
	[Route("api/[controller]")]
	public class ClientesController : ControllerBase
	{
		private readonly IClientesDomain domain;

		/// <summary>
		/// Inyecta el dominio del módulo Clientes.
		/// </summary>
		public ClientesController(IClientesDomain domain)
		{
			this.domain = domain;
		}

		/// <summary>
		/// Galería y listado paginado/filtrado de clientes con sus catálogos y conteos. Route: api/Clientes/PostGetGaleria.
		/// </summary>
		[HttpPost("PostGetGaleria")]
		public async Task<IActionResult> PostGetGaleria([FromBody] DtoGetClientesGaleria postModel)
		{
			var result = await domain.GetGaleria(postModel);
			if (result.IsSuccess)
			{
				return Ok(result);
			}

			return BadRequest(result);
		}

		/// <summary>
		/// Ficha integral, logística de atención, días de visita y GPS del cliente. Route: api/Clientes/PostGetExpediente.
		/// </summary>
		[HttpPost("PostGetExpediente")]
		public async Task<IActionResult> PostGetExpediente([FromBody] DtoGetClienteExpediente postModel)
		{
			var result = await domain.GetExpediente(postModel);
			if (result.IsSuccess)
			{
				return Ok(result);
			}

			return BadRequest(result);
		}

		/// <summary>
		/// Serie temporal de compras y detección de cambios por sabor/presentación. Route: api/Clientes/PostGetEvolucionYMix.
		/// </summary>
		[HttpPost("PostGetEvolucionYMix")]
		public async Task<IActionResult> PostGetEvolucionYMix([FromBody] DtoGetClienteEvolucionYMix postModel)
		{
			var result = await domain.GetEvolucionYMix(postModel);
			if (result.IsSuccess)
			{
				return Ok(result);
			}

			return BadRequest(result);
		}

		/// <summary>
		/// Ranking de sabores/presentaciones, historial de pedidos y visitas sin venta. Route: api/Clientes/PostGetHistorial.
		/// </summary>
		[HttpPost("PostGetHistorial")]
		public async Task<IActionResult> PostGetHistorial([FromBody] DtoGetClienteHistorial postModel)
		{
			var result = await domain.GetHistorial(postModel);
			if (result.IsSuccess)
			{
				return Ok(result);
			}

			return BadRequest(result);
		}

		/// <summary>
		/// Guarda o limpia el giro comercial manual del cliente en TAMIA.ClienteSegmento. Route: api/Clientes/PostSaveGiro.
		/// </summary>
		[HttpPost("PostSaveGiro")]
		public async Task<IActionResult> PostSaveGiro([FromBody] DtoSaveClienteGiro postModel)
		{
			var result = await domain.SaveGiro(postModel);
			if (result.IsSuccess)
			{
				return Ok(result);
			}

			return BadRequest(result);
		}
	}
}
