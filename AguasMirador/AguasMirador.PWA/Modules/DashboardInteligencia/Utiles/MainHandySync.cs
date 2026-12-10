using EngramaCoreStandar.Dapper.Results;
using EngramaCoreStandar.Results;
using EngramaCoreStandar.Servicios;

using AguasMirador.Share.DtoModels.HandySync;
using AguasMirador.Share.Objects.HandySync;

namespace AguasMirador.PWA.Modules.DashboardInteligencia.Utiles
{
    /// <summary>
    /// Main* de la sincronización Handy: estado, guardado de API key y sync inmediata
    /// contra <c>api/HandySync/Post*</c>.
    /// </summary>
    public class MainHandySync
    {
        private const string url = "api/HandySync";

        private readonly IHttpService _httpService;
        private readonly IValidaServicioService _validaServicioService;

        /// <summary>Último estado de sincronización recibido.</summary>
        public HandySyncEstado? Estado { get; private set; }

        /// <summary>Resultado de la última sincronización disparada.</summary>
        public HandySyncResultado? UltimoResultado { get; private set; }

        /// <summary>Estado del último probe exhaustivo Handy.</summary>
        public HandyProbeEstado? ProbeEstado { get; private set; }

        /// <summary>Último mensaje de severidad devuelto por cualquier llamada.</summary>
        public SeverityMessage? UltimoMensaje { get; private set; }

        /// <summary>Construye el Main con los servicios Engrama (se crea manualmente en Index).</summary>
        public MainHandySync(IHttpService httpService, IValidaServicioService validaServicioService)
        {
            _httpService = httpService;
            _validaServicioService = validaServicioService;
        }

        /// <summary>api/HandySync/PostGetEstado — lee config + conteos del espejo.</summary>
        public async Task<SeverityMessage> PostGetEstado(int iIdEmpresa = 1)
        {
            var apiUrl = url + "/PostGetEstado";
            var model = new DtoGetHandySyncEstado { iIdEmpresa = iIdEmpresa };

            var response = await _httpService.Post<DtoGetHandySyncEstado, Response<HandySyncEstado>>(apiUrl, model);

            // Evita snackbar ilegible (HttpResponseMessage.ToString) cuando no hay envelope Engrama.
            if (!response.Success)
            {
                var msg = !string.IsNullOrWhiteSpace(response.Response?.Message)
                    ? response.Response.Message
                    : "No se pudo contactar la API (¿está corriendo en http://localhost:5320?).";
                UltimoMensaje = new SeverityMessage(false, msg, SeverityTag.Error);
                return UltimoMensaje;
            }

            var validacion = _validaServicioService.ValidadionServicio(response,
                onSuccess: data => Estado = data);

            UltimoMensaje = validacion;
            return validacion;
        }

        /// <summary>api/HandySync/PostSaveApiKey — guarda token, auto-sync y días de backfill.</summary>
        public async Task<SeverityMessage> PostSaveApiKey(DtoSaveHandyApiKey model)
        {
            var apiUrl = url + "/PostSaveApiKey";

            var response = await _httpService.Post<DtoSaveHandyApiKey, Response<HandyApiKeyInfo>>(apiUrl, model);

            // Si HTTP 400, ValidadionServicio muestra HttpResponseMessage.ToString() (ilegible).
            // Preferir el Message del envelope Engrama cuando exista.
            if (!response.Success && response.Response is not null
                && !string.IsNullOrWhiteSpace(response.Response.Message))
            {
                UltimoMensaje = new SeverityMessage(false, response.Response.Message, SeverityTag.Error);
                return UltimoMensaje;
            }

            var validacion = _validaServicioService.ValidadionServicio(response,
                onSuccess: data =>
                {
                    // Refleja de inmediato la key enmascarada sin esperar otro PostGetEstado
                    Estado ??= new HandySyncEstado();
                    Estado.bTieneToken = data.bGuardado;
                    Estado.vchApiKeyMasked = data.vchApiKeyMasked;
                    Estado.bAutoSync = data.bAutoSync;
                    Estado.iBackfillDias = model.iBackfillDias;
                });

            UltimoMensaje = validacion;
            return validacion;
        }

        /// <summary>
        /// api/HandySync/PostSyncNow — encola sync en segundo plano (la API responde al instante).
        /// <paramref name="bFullBackfill"/> = true pide backfill (reanuda desde cursor si ya avanzó).
        /// </summary>
        public async Task<SeverityMessage> PostSyncNow(bool bFullBackfill, int iIdEmpresa = 1)
        {
            var apiUrl = url + "/PostSyncNow";
            var model = new DtoSyncHandyNow { iIdEmpresa = iIdEmpresa, bFullBackfill = bFullBackfill };

            var response = await _httpService.Post<DtoSyncHandyNow, Response<HandySyncResultado>>(apiUrl, model);

            if (!response.Success)
            {
                var msg = !string.IsNullOrWhiteSpace(response.Response?.Message)
                    ? response.Response.Message
                    : "No se pudo encolar la sincronización Handy.";
                UltimoMensaje = new SeverityMessage(false, msg, SeverityTag.Error);
                return UltimoMensaje;
            }

            var validacion = _validaServicioService.ValidadionServicio(response,
                onSuccess: data => UltimoResultado = data);

            // Preferir el Message del envelope (texto de "encolada en segundo plano")
            if (validacion.bResult && !string.IsNullOrWhiteSpace(response.Response?.Message))
            {
                UltimoMensaje = new SeverityMessage(true, response.Response.Message, SeverityTag.Info);
                return UltimoMensaje;
            }

            UltimoMensaje = validacion;
            return validacion;
        }

        /// <summary>
        /// api/HandySync/PostProbeAll — encola probe de todos los GET Handy v2.
        /// </summary>
        public async Task<SeverityMessage> PostProbeAll(int iIdEmpresa = 1)
        {
            var apiUrl = url + "/PostProbeAll";
            var model = new DtoProbeHandyAll { iIdEmpresa = iIdEmpresa };

            var response = await _httpService.Post<DtoProbeHandyAll, Response<object>>(apiUrl, model);

            if (!response.Success)
            {
                var msg = !string.IsNullOrWhiteSpace(response.Response?.Message)
                    ? response.Response.Message
                    : "No se pudo encolar el probe Handy.";
                UltimoMensaje = new SeverityMessage(false, msg, SeverityTag.Error);
                return UltimoMensaje;
            }

            var validacion = _validaServicioService.ValidadionServicio(response, onSuccess: _ => { });
            if (validacion.bResult && !string.IsNullOrWhiteSpace(response.Response?.Message))
            {
                UltimoMensaje = new SeverityMessage(true, response.Response.Message, SeverityTag.Info);
                return UltimoMensaje;
            }

            UltimoMensaje = validacion;
            return validacion;
        }

        /// <summary>api/HandySync/PostGetProbeLast — lee bitácora del último probe.</summary>
        public async Task<SeverityMessage> PostGetProbeLast(int iIdEmpresa = 1)
        {
            var apiUrl = url + "/PostGetProbeLast";
            var model = new DtoProbeHandyAll { iIdEmpresa = iIdEmpresa };

            var response = await _httpService.Post<DtoProbeHandyAll, Response<HandyProbeEstado>>(apiUrl, model);

            if (!response.Success)
            {
                var msg = !string.IsNullOrWhiteSpace(response.Response?.Message)
                    ? response.Response.Message
                    : "No se pudo leer el último probe.";
                UltimoMensaje = new SeverityMessage(false, msg, SeverityTag.Error);
                return UltimoMensaje;
            }

            var validacion = _validaServicioService.ValidadionServicio(response,
                onSuccess: data => ProbeEstado = data);
            UltimoMensaje = validacion;
            return validacion;
        }
    }
}
