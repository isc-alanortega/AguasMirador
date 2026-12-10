using EngramaCoreStandar.Dapper.Results;
using EngramaCoreStandar.Results;
using EngramaCoreStandar.Servicios;

using AguasMirador.Share.DtoModels.DashboardInteligencia;
using AguasMirador.Share.Objects.DashboardInteligencia;

namespace AguasMirador.PWA.Modules.DashboardInteligencia.Utiles
{
    /// <summary>
    /// Main* del dashboard TAMIA: llama a <c>api/DashboardInteligencia/Post*</c> y conserva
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

        /// <summary>Filas KPI/PARETO/SEGMENTO/ZONA/RIESGO/COHORTE del último PostGetClientesCrecimiento.</summary>
        public IList<ClientesCrecimientoRow> LstClientesCrecimiento { get; private set; } = new List<ClientesCrecimientoRow>();

        /// <summary>Último resultset de drill-down (producto/ruta/cliente/ticket).</summary>
        public IList<DashboardDetalleRow> LstDetalle { get; private set; } = new List<DashboardDetalleRow>();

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

        /// <summary>Tab 4 — api/DashboardInteligencia/PostGetClientesCrecimiento.</summary>
        public async Task<SeverityMessage> PostGetClientesCrecimiento(DtoGetDashboardFiltro filtro)
        {
            var apiUrl = url + "/PostGetClientesCrecimiento";

            var response = await _httpService.Post<DtoGetDashboardFiltro, Response<List<ClientesCrecimientoRow>>>(apiUrl, filtro);
            LstClientesCrecimiento = new List<ClientesCrecimientoRow>();
            var validacion = _validaServicioService.ValidadionServicio(response,
                onSuccess: data => LstClientesCrecimiento = data.ToList());

            UltimoMensaje = validacion;
            return validacion;
        }

        /// <summary>Drill-down sabor/presentación — api/DashboardInteligencia/PostGetProductoDetalle.</summary>
        public async Task<SeverityMessage> PostGetProductoDetalle(DtoGetProductoDetalle filtro)
        {
            var apiUrl = url + "/PostGetProductoDetalle";
            var response = await _httpService.Post<DtoGetProductoDetalle, Response<List<DashboardDetalleRow>>>(apiUrl, filtro);
            LstDetalle = new List<DashboardDetalleRow>();
            var validacion = _validaServicioService.ValidadionServicio(response,
                onSuccess: data => LstDetalle = data.ToList());
            UltimoMensaje = validacion;
            return validacion;
        }

        /// <summary>Drill-down ruta/vendedor — api/DashboardInteligencia/PostGetRutaDetalle.</summary>
        public async Task<SeverityMessage> PostGetRutaDetalle(DtoGetRutaDetalle filtro)
        {
            var apiUrl = url + "/PostGetRutaDetalle";
            var response = await _httpService.Post<DtoGetRutaDetalle, Response<List<DashboardDetalleRow>>>(apiUrl, filtro);
            LstDetalle = new List<DashboardDetalleRow>();
            var validacion = _validaServicioService.ValidadionServicio(response,
                onSuccess: data => LstDetalle = data.ToList());
            UltimoMensaje = validacion;
            return validacion;
        }

        /// <summary>Ticket de pedido — api/DashboardInteligencia/PostGetPedidoTicket.</summary>
        public async Task<SeverityMessage> PostGetPedidoTicket(DtoGetPedidoTicket filtro)
        {
            var apiUrl = url + "/PostGetPedidoTicket";
            var response = await _httpService.Post<DtoGetPedidoTicket, Response<List<DashboardDetalleRow>>>(apiUrl, filtro);
            LstDetalle = new List<DashboardDetalleRow>();
            var validacion = _validaServicioService.ValidadionServicio(response,
                onSuccess: data => LstDetalle = data.ToList());
            UltimoMensaje = validacion;
            return validacion;
        }

        /// <summary>Detalle cliente — api/DashboardInteligencia/PostGetClienteDetalle.</summary>
        public async Task<SeverityMessage> PostGetClienteDetalle(DtoGetClienteDetalle filtro)
        {
            var apiUrl = url + "/PostGetClienteDetalle";
            var response = await _httpService.Post<DtoGetClienteDetalle, Response<List<DashboardDetalleRow>>>(apiUrl, filtro);
            LstDetalle = new List<DashboardDetalleRow>();
            var validacion = _validaServicioService.ValidadionServicio(response,
                onSuccess: data => LstDetalle = data.ToList());
            UltimoMensaje = validacion;
            return validacion;
        }

        /// <summary>Clientes de un motivo sin venta — api/DashboardInteligencia/PostGetMotivoSinVentaDetalle.</summary>
        public async Task<SeverityMessage> PostGetMotivoSinVentaDetalle(DtoGetMotivoSinVentaDetalle filtro)
        {
            var apiUrl = url + "/PostGetMotivoSinVentaDetalle";
            var response = await _httpService.Post<DtoGetMotivoSinVentaDetalle, Response<List<DashboardDetalleRow>>>(apiUrl, filtro);
            LstDetalle = new List<DashboardDetalleRow>();
            var validacion = _validaServicioService.ValidadionServicio(response,
                onSuccess: data => LstDetalle = data.ToList());
            UltimoMensaje = validacion;
            return validacion;
        }

        /// <summary>Filas del último PostGetClientesPareto (RESUMEN + PARETO).</summary>
        public IList<ClientesCrecimientoRow> LstClientesPareto { get; private set; } = new List<ClientesCrecimientoRow>();

        /// <summary>Pareto paginado — api/DashboardInteligencia/PostGetClientesPareto.</summary>
        public async Task<SeverityMessage> PostGetClientesPareto(DtoGetClientesPareto filtro)
        {
            var apiUrl = url + "/PostGetClientesPareto";
            var response = await _httpService.Post<DtoGetClientesPareto, Response<List<ClientesCrecimientoRow>>>(apiUrl, filtro);
            LstClientesPareto = new List<ClientesCrecimientoRow>();
            var validacion = _validaServicioService.ValidadionServicio(response,
                onSuccess: data => LstClientesPareto = data.ToList());
            UltimoMensaje = validacion;
            return validacion;
        }
    }
}
