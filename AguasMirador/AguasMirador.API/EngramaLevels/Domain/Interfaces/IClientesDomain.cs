using EngramaCoreStandar.Results;

using AguasMirador.Share.DtoModels.Clientes;
using AguasMirador.Share.Objects.Clientes;

namespace AguasMirador.API.EngramaLevels.Domain.Interfaces
{
	/// <summary>
	/// Contrato de dominio Engrama para el módulo Clientes (Galería y Expediente Comercial).
	/// </summary>
	public interface IClientesDomain
	{
		/// <summary>Consulta la galería/lista paginada y filtrada de clientes con sus catálogos y conteos.</summary>
		Task<Response<IEnumerable<ClienteGaleriaRow>>> GetGaleria(DtoGetClientesGaleria postModel);

		/// <summary>Consulta la ficha integral, logística, matriz de días de visita y GPS de un cliente.</summary>
		Task<Response<IEnumerable<ClienteExpedienteRow>>> GetExpediente(DtoGetClienteExpediente postModel);

		/// <summary>Consulta la serie de evolución de compras y detector de cambios por sabor/presentación.</summary>
		Task<Response<IEnumerable<ClienteEvolucionRow>>> GetEvolucionYMix(DtoGetClienteEvolucionYMix postModel);

		/// <summary>Consulta el ranking de sabores, historial cronológico de pedidos y visitas sin venta.</summary>
		Task<Response<IEnumerable<ClienteHistorialRow>>> GetHistorial(DtoGetClienteHistorial postModel);

		/// <summary>Asigna o actualiza el giro comercial del cliente en TAMIA.ClienteSegmento.</summary>
		Task<Response<ClienteGiroResult>> SaveGiro(DtoSaveClienteGiro postModel);
	}
}
