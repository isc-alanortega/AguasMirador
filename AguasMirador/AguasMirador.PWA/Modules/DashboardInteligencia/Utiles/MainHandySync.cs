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
        /// api/HandySync/PostSyncNow — dispara sync inmediata.
        /// <paramref name="bFullBackfill"/> = true fuerza re-sync completo desde la ventana de backfill.
        /// </summary>
        public async Task<SeverityMessage> PostSyncNow(bool bFullBackfill, int iIdEmpresa = 1)
        {
            var apiUrl = url + "/PostSyncNow";
            var model = new DtoSyncHandyNow { iIdEmpresa = iIdEmpresa, bFullBackfill = bFullBackfill };

            var response = await _httpService.Post<DtoSyncHandyNow, Response<HandySyncResultado>>(apiUrl, model);
            var validacion = _validaServicioService.ValidadionServicio(response,
                onSuccess: data => UltimoResultado = data);

            UltimoMensaje = validacion;
            return validacion;
        }
    }
}
