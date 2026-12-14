using EngramaCoreStandar.Dapper.Results;
using EngramaCoreStandar.Results;
using EngramaCoreStandar.Servicios;

using AguasMirador.Share.DtoModels.Clientes;
using AguasMirador.Share.Objects.Clientes;

namespace AguasMirador.PWA.Modules.Clientes.Utiles
{
	/// <summary>
	/// Servicio cliente Engrama (Main*) para consumir <c>api/Clientes/Post*</c>.
	/// </summary>
	public class MainClientes
	{
		private const string Url = "api/Clientes";

		private readonly IHttpService _httpService;
		private readonly IValidaServicioService _validaServicioService;

		/// <summary>Filas tipadas devueltas por PostGetGaleria (RESUMEN / FILTRO_* / CLIENTE).</summary>
		public IList<ClienteGaleriaRow> LstGaleria { get; private set; } = new List<ClienteGaleriaRow>();

		/// <summary>Filas tipadas devueltas por PostGetExpediente (FICHA / DIA_SEMANA / MOTIVO_VISITA / GIRO_CATALOGO).</summary>
		public IList<ClienteExpedienteRow> LstExpediente { get; private set; } = new List<ClienteExpedienteRow>();

		/// <summary>Filas tipadas devueltas por PostGetEvolucionYMix (KPI_PERIODO / SERIE / CAMBIO_PRODUCTO).</summary>
		public IList<ClienteEvolucionRow> LstEvolucion { get; private set; } = new List<ClienteEvolucionRow>();

		/// <summary>Filas tipadas devueltas por PostGetHistorial (RANKING_SABOR / PEDIDO / VISITA_SIN_VENTA).</summary>
		public IList<ClienteHistorialRow> LstHistorial { get; private set; } = new List<ClienteHistorialRow>();

		/// <summary>Resultado del último guardado de giro comercial.</summary>
		public ClienteGiroResult? UltimoGiroGuardado { get; private set; }

		/// <summary>Último mensaje de validación HTTP.</summary>
		public SeverityMessage? UltimoMensaje { get; private set; }

		/// <summary>
		/// Inicializa el servicio HTTP Engrama del módulo Clientes.
		/// </summary>
		public MainClientes(IHttpService httpService, IValidaServicioService validaServicioService)
		{
			_httpService = httpService;
			_validaServicioService = validaServicioService;
		}

		/// <summary>Consulta la galería/listado paginado de clientes y sus conteos/catálogos.</summary>
		public async Task<SeverityMessage> PostGetGaleria(DtoGetClientesGaleria filtro)
		{
			var response = await _httpService.Post<DtoGetClientesGaleria, Response<List<ClienteGaleriaRow>>>(
				$"{Url}/PostGetGaleria", filtro);

			LstGaleria = new List<ClienteGaleriaRow>();
			var validacion = _validaServicioService.ValidadionServicio(response,
				onSuccess: data => LstGaleria = data.ToList());

			UltimoMensaje = validacion;
			return validacion;
		}

		/// <summary>Consulta el expediente general, logística, matriz de visita y GPS de un cliente.</summary>
		public async Task<SeverityMessage> PostGetExpediente(DtoGetClienteExpediente filtro)
		{
			var response = await _httpService.Post<DtoGetClienteExpediente, Response<List<ClienteExpedienteRow>>>(
				$"{Url}/PostGetExpediente", filtro);

			LstExpediente = new List<ClienteExpedienteRow>();
			var validacion = _validaServicioService.ValidadionServicio(response,
				onSuccess: data => LstExpediente = data.ToList());

			UltimoMensaje = validacion;
			return validacion;
		}

		/// <summary>Consulta la evolución temporal de compras y los cambios por sabor/presentación.</summary>
		public async Task<SeverityMessage> PostGetEvolucionYMix(DtoGetClienteEvolucionYMix filtro)
		{
			var response = await _httpService.Post<DtoGetClienteEvolucionYMix, Response<List<ClienteEvolucionRow>>>(
				$"{Url}/PostGetEvolucionYMix", filtro);

			LstEvolucion = new List<ClienteEvolucionRow>();
			var validacion = _validaServicioService.ValidadionServicio(response,
				onSuccess: data => LstEvolucion = data.ToList());

			UltimoMensaje = validacion;
			return validacion;
		}

		/// <summary>Consulta el ranking de sabores/presentaciones, historial de pedidos y visitas sin venta.</summary>
		public async Task<SeverityMessage> PostGetHistorial(DtoGetClienteHistorial filtro)
		{
			var response = await _httpService.Post<DtoGetClienteHistorial, Response<List<ClienteHistorialRow>>>(
				$"{Url}/PostGetHistorial", filtro);

			LstHistorial = new List<ClienteHistorialRow>();
			var validacion = _validaServicioService.ValidadionServicio(response,
				onSuccess: data => LstHistorial = data.ToList());

			UltimoMensaje = validacion;
			return validacion;
		}

		/// <summary>Actualiza o limpia manualmente el giro comercial del cliente en TAMIA.ClienteSegmento.</summary>
		public async Task<SeverityMessage> PostSaveGiro(DtoSaveClienteGiro postModel)
		{
			var response = await _httpService.Post<DtoSaveClienteGiro, Response<ClienteGiroResult>>(
				$"{Url}/PostSaveGiro", postModel);

			UltimoGiroGuardado = null;
			var validacion = _validaServicioService.ValidadionServicio(response,
				onSuccess: data => UltimoGiroGuardado = data);

			UltimoMensaje = validacion;
			return validacion;
		}
	}
}
