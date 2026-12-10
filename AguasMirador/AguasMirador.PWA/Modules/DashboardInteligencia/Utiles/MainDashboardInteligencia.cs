using EngramaCoreStandar.Dapper.Results;
using EngramaCoreStandar.Results;
using EngramaCoreStandar.Servicios;

using AguasMirador.Share.DtoModels.DashboardInteligencia;
using AguasMirador.Share.Objects.DashboardInteligencia;

namespace AguasMirador.PWA.Modules.DashboardInteligencia.Utiles
{
    /// <summary>
    /// Main* del dashboard TAIMA: llama a <c>api/DashboardInteligencia/Post*</c> y conserva
    /// el último resultado y el último <see cref="SeverityMessage"/> por consulta.
    /// </summary>
    public class MainDashboardInteligencia
    {
        private const string url = "api/DashboardInteligencia";

        private readonly IHttpService _httpService;
        private readonly IValidaServicioService _validaServicioService;

        /// <summary>Filas KPI/SERIE/RUTA/ALERTA del último PostGetEstadoGeneral.</summary>
        public IList<DashboardEstadoGeneralRow> LstEstadoGeneral { get; private set; } = new List<DashboardEstadoGeneralRow>();

        /// <summary>Filas SABOR/GIRO del último PostGetMetricasMercado.</summary>
        public IList<MetricasMercadoMermaRow> LstMetricasMercado { get; private set; } = new List<MetricasMercadoMermaRow>();

        /// <summary>Filas VENDEDOR/MOTIVO del último PostGetDesempeno.</summary>
        public IList<DesempenoVendedorRutaRow> LstDesempeno { get; private set; } = new List<DesempenoVendedorRutaRow>();

        /// <summary>Último mensaje de severidad devuelto por cualquier consulta.</summary>
        public SeverityMessage? UltimoMensaje { get; private set; }

        /// <summary>
        /// Construye el Main con los servicios Engrama (se crea manualmente, como <c>MainTest</c>).
        /// </summary>
        public MainDashboardInteligencia(IHttpService httpService, IValidaServicioService validaServicioService)
        {
            _httpService = httpService;
            _validaServicioService = validaServicioService;
        }

        /// <summary>Tab 1 — api/DashboardInteligencia/PostGetEstadoGeneral.</summary>
        public async Task<SeverityMessage> PostGetEstadoGeneral(DtoGetDashboardFiltro filtro)
        {
            var apiUrl = url + "/PostGetEstadoGeneral";

            var response = await _httpService.Post<DtoGetDashboardFiltro, Response<List<DashboardEstadoGeneralRow>>>(apiUrl, filtro);
            // Ante error (sin filas) se limpia la lista para no mostrar datos de otro periodo
            LstEstadoGeneral = new List<DashboardEstadoGeneralRow>();
            var validacion = _validaServicioService.ValidadionServicio(response,
                onSuccess: data => LstEstadoGeneral = data.ToList());

            UltimoMensaje = validacion;
            return validacion;
        }

        /// <summary>Tab 2 — api/DashboardInteligencia/PostGetMetricasMercado.</summary>
        public async Task<SeverityMessage> PostGetMetricasMercado(DtoGetDashboardFiltro filtro)
        {
            var apiUrl = url + "/PostGetMetricasMercado";

            var response = await _httpService.Post<DtoGetDashboardFiltro, Response<List<MetricasMercadoMermaRow>>>(apiUrl, filtro);
            LstMetricasMercado = new List<MetricasMercadoMermaRow>();
            var validacion = _validaServicioService.ValidadionServicio(response,
                onSuccess: data => LstMetricasMercado = data.ToList());

            UltimoMensaje = validacion;
            return validacion;
        }

        /// <summary>Tab 3 — api/DashboardInteligencia/PostGetDesempeno.</summary>
        public async Task<SeverityMessage> PostGetDesempeno(DtoGetDashboardFiltro filtro)
        {
            var apiUrl = url + "/PostGetDesempeno";

            var response = await _httpService.Post<DtoGetDashboardFiltro, Response<List<DesempenoVendedorRutaRow>>>(apiUrl, filtro);
            LstDesempeno = new List<DesempenoVendedorRutaRow>();
            var validacion = _validaServicioService.ValidadionServicio(response,
                onSuccess: data => LstDesempeno = data.ToList());

            UltimoMensaje = validacion;
            return validacion;
        }
    }
}
