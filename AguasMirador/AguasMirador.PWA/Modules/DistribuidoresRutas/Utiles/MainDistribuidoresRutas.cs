using EngramaCoreStandar.Dapper.Results;
using EngramaCoreStandar.Results;
using EngramaCoreStandar.Servicios;

using AguasMirador.Share.DtoModels.DistribuidoresRutas;
using AguasMirador.Share.Objects.DistribuidoresRutas;

namespace AguasMirador.PWA.Modules.DistribuidoresRutas.Utiles
{
	/// <summary>
	/// Servicio cliente Engrama (Main*) para consumir <c>api/DistribuidoresRutas/Post*</c>.
	/// </summary>
	public class MainDistribuidoresRutas
	{
		private const string Url = "api/DistribuidoresRutas";

		private readonly IHttpService _httpService;
		private readonly IValidaServicioService _validaServicioService;

		/// <summary>Lista de distribuidores devuelta por PostGetResumen.</summary>
		public IList<DistribuidorResumenRow> LstDistribuidores { get; private set; } = new List<DistribuidorResumenRow>();

		/// <summary>Filas tipadas (PERFIL / PRODUCTO / RUTA_HABITUAL / JORNADA_REAL) de PostGetPerfil.</summary>
		public IList<DistribuidorPerfilRow> LstPerfil { get; private set; } = new List<DistribuidorPerfilRow>();

		/// <summary>Paradas secuenciales (#1..#N) de la ruta activa devueltas por PostGetItinerario.</summary>
		public IList<DistribuidorParadaRow> LstItinerario { get; private set; } = new List<DistribuidorParadaRow>();

		/// <summary>Cartera completa del distribuidor devuelta por PostGetCartera.</summary>
		public IList<DistribuidorCarteraRow> LstCartera { get; private set; } = new List<DistribuidorCarteraRow>();

		/// <summary>Último mensaje de validación HTTP.</summary>
		public SeverityMessage? UltimoMensaje { get; private set; }

		/// <summary>
		/// Inicializa el servicio HTTP Engrama del módulo Distribuidores y Rutas.
		/// </summary>
		public MainDistribuidoresRutas(IHttpService httpService, IValidaServicioService validaServicioService)
		{
			_httpService = httpService;
			_validaServicioService = validaServicioService;
		}

		/// <summary>Consulta el directorio resumen de distribuidores activos.</summary>
		public async Task<SeverityMessage> PostGetResumen(DtoGetDistribuidoresResumen filtro)
		{
			var response = await _httpService.Post<DtoGetDistribuidoresResumen, Response<List<DistribuidorResumenRow>>>(
				$"{Url}/PostGetResumen", filtro);

			LstDistribuidores = new List<DistribuidorResumenRow>();
			var validacion = _validaServicioService.ValidadionServicio(response,
				onSuccess: data => LstDistribuidores = data.ToList());

			UltimoMensaje = validacion;
			return validacion;
		}

		/// <summary>Consulta el perfil detallado, productos y catálogo de rutas/jornadas de un distribuidor.</summary>
		public async Task<SeverityMessage> PostGetPerfil(DtoGetDistribuidorPerfil filtro)
		{
			var response = await _httpService.Post<DtoGetDistribuidorPerfil, Response<List<DistribuidorPerfilRow>>>(
				$"{Url}/PostGetPerfil", filtro);

			LstPerfil = new List<DistribuidorPerfilRow>();
			var validacion = _validaServicioService.ValidadionServicio(response,
				onSuccess: data => LstPerfil = data.ToList());

			UltimoMensaje = validacion;
			return validacion;
		}

		/// <summary>Consulta el itinerario secuencial (#1..#N) y coordenadas GPS de una ruta o jornada.</summary>
		public async Task<SeverityMessage> PostGetItinerario(DtoGetDistribuidorRutaItinerario filtro)
		{
			var response = await _httpService.Post<DtoGetDistribuidorRutaItinerario, Response<List<DistribuidorParadaRow>>>(
				$"{Url}/PostGetItinerario", filtro);

			LstItinerario = new List<DistribuidorParadaRow>();
			var validacion = _validaServicioService.ValidadionServicio(response,
				onSuccess: data => LstItinerario = data.ToList());

			UltimoMensaje = validacion;
			return validacion;
		}

		/// <summary>Consulta la cartera completa de clientes asignados al distribuidor.</summary>
		public async Task<SeverityMessage> PostGetCartera(DtoGetDistribuidorCartera filtro)
		{
			var response = await _httpService.Post<DtoGetDistribuidorCartera, Response<List<DistribuidorCarteraRow>>>(
				$"{Url}/PostGetCartera", filtro);

			LstCartera = new List<DistribuidorCarteraRow>();
			var validacion = _validaServicioService.ValidadionServicio(response,
				onSuccess: data => LstCartera = data.ToList());

			UltimoMensaje = validacion;
			return validacion;
		}
	}
}
