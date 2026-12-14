using System.Text.RegularExpressions;

using EngramaCoreStandar.Dapper.Results;
using EngramaCoreStandar.Servicios;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;

using AguasMirador.PWA.Modules.Clientes.Components;
using AguasMirador.PWA.Modules.Clientes.Utiles;
using AguasMirador.PWA.Modules.DashboardInteligencia.Services;
using AguasMirador.PWA.Modules.DashboardInteligencia.Utiles;
using AguasMirador.PWA.Shared.Common;
using AguasMirador.PWA.Shared.Reportes;
using AguasMirador.PWA.Shared.Workspace;
using AguasMirador.Share.DtoModels.Clientes;
using AguasMirador.Share.DtoModels.Reportes;
using AguasMirador.Share.Objects.Clientes;

namespace AguasMirador.PWA.Modules.Clientes
{
	/// <summary>
	/// Pantalla principal del módulo Clientes: Galería / Lista paginada con filtros dinámicos y apertura de Expediente en pestaña propia.
	/// </summary>
	public partial class PageClientes : EngramaComponent
	{
		[Inject] private IHttpService HttpService { get; set; } = default!;
		[Inject] private IValidaServicioService ValidaServicioService { get; set; } = default!;
		[Inject] private MockDashboardService MockDashboardService { get; set; } = default!;
		[Inject] private IJSRuntime JS { get; set; } = default!;
		[Inject] private IDialogService DialogService { get; set; } = default!;

		/// <summary>Servicio HTTP Engrama del módulo Clientes.</summary>
		[Parameter] public MainClientes? Main { get; set; }

		/// <summary>Servicio del dashboard para abrir tickets desglosados de pedidos.</summary>
		[Parameter] public DashboardApiService? DashboardApi { get; set; }

		private MainClientes _main = default!;
		private MainReportes _reportes = default!;
		private DashboardApiService _dashboardApi = default!;

		private bool _cargando = true;
		private bool _vistaLista;

		private string _periodoClave = "30D";
		private DateTime _fechaInicio = DateTime.Today.AddDays(-29);
		private DateTime _fechaFin = DateTime.Today;

		private string _busqueda = string.Empty;
		private int _vendedorFiltro;
		private int _zonaFiltro;
		private int _diaFiltro;
		private string _giroFiltro = "TODOS";
		private string _tendenciaFiltro = string.Empty;
		private string _orden = "VENTA_DESC";

		private int _paginaActual = 1;
		private int _pageSize = 24;

		private ClienteGaleriaRow? _resumen;
		private List<ClienteGaleriaRow> _clientes = new();
		private List<ClienteGaleriaRow> _catalogoVendedores = new();
		private List<ClienteGaleriaRow> _catalogoZonas = new();
		private List<ClienteGaleriaRow> _catalogoGiros = new();

		private bool TieneFiltrosActivos =>
			!string.IsNullOrWhiteSpace(_busqueda)
			|| _vendedorFiltro > 0
			|| _zonaFiltro > 0
			|| _diaFiltro > 0
			|| (_giroFiltro != "TODOS" && !string.IsNullOrWhiteSpace(_giroFiltro))
			|| !string.IsNullOrWhiteSpace(_tendenciaFiltro);

		private int TotalPaginas =>
			_resumen is null || _resumen.iTotalFiltrado <= 0
				? 1
				: (int)Math.Ceiling((double)_resumen.iTotalFiltrado / _pageSize);

		private int RangoInicio =>
			_resumen is null || _resumen.iTotalFiltrado == 0
				? 0
				: ((_paginaActual - 1) * _pageSize) + 1;

		private int RangoFin =>
			_resumen is null || _resumen.iTotalFiltrado == 0
				? 0
				: Math.Min(_paginaActual * _pageSize, _resumen.iTotalFiltrado);

		/// <inheritdoc />
		protected override async Task OnInitializedAsync()
		{
			_main = Main ?? new MainClientes(HttpService, ValidaServicioService);
			_reportes = new MainReportes(HttpService, ValidaServicioService);
			_dashboardApi = DashboardApi ?? new DashboardApiService(
				new MainDashboardInteligencia(HttpService, ValidaServicioService),
				MockDashboardService);

			AplicarRangoPorClave(_periodoClave);
			RefreshToolbarMenu();
			await CargarGaleriaAsync();
		}

		/// <inheritdoc />
		protected override List<MenuItemModel> GetMenuItems() =>
			MainReportes.CrearBotonesBarraAcciones(
				this,
				() => _reportes.DescargarEnUnClicAsync(ConstruirDtoReporte(), "PDF", JS, Loading, Snackbar),
				() => _reportes.DescargarEnUnClicAsync(ConstruirDtoReporte(), "EXCEL", JS, Loading, Snackbar),
				() => MainReportes.AbrirDialogoCorreoAsync(DialogService, ConstruirDtoReporte(), "Reporte General de Cartera de Clientes"),
				"Cartera de Clientes");

		private DtoGenerarReporte ConstruirDtoReporte() => new()
		{
			iIdEmpresa = 1,
			vchTipoReporte = "CLIENTES_GALERIA",
			dtFechaInicio = _fechaInicio,
			dtFechaFin = _fechaFin,
			vchBusqueda = string.IsNullOrWhiteSpace(_busqueda) ? null : _busqueda.Trim(),
			iIdVendedor = _vendedorFiltro,
			iIdZona = _zonaFiltro,
			iDiaSemana = _diaFiltro,
			vchGiro = _giroFiltro == "TODOS" ? null : _giroFiltro,
			vchTendencia = string.IsNullOrWhiteSpace(_tendenciaFiltro) ? null : _tendenciaFiltro,
			vchOrden = _orden
		};

		private void AplicarRangoPorClave(string clave)
		{
			var hoy = DateTime.Today;
			switch (clave)
			{
				case "MES":
					_fechaInicio = new DateTime(hoy.Year, hoy.Month, 1);
					_fechaFin = hoy;
					break;
				case "TRIM":
					_fechaInicio = hoy.AddDays(-89);
					_fechaFin = hoy;
					break;
				case "ANIO":
					_fechaInicio = new DateTime(hoy.Year, 1, 1);
					_fechaFin = hoy;
					break;
				default:
					_fechaInicio = hoy.AddDays(-29);
					_fechaFin = hoy;
					break;
			}
		}

		private Variant PeriodoVariant(string clave) =>
			_periodoClave == clave ? Variant.Filled : Variant.Outlined;

		private async Task CambiarPeriodoAsync(string clave)
		{
			_periodoClave = clave;
			AplicarRangoPorClave(clave);
			_paginaActual = 1;
			await CargarGaleriaAsync();
		}

		private async Task CargarGaleriaAsync()
		{
			_cargando = true;
			StateHasChanged();

			var dto = new DtoGetClientesGaleria
			{
				iIdEmpresa = 1,
				dtFechaInicio = _fechaInicio,
				dtFechaFin = _fechaFin,
				vchBusqueda = string.IsNullOrWhiteSpace(_busqueda) ? null : _busqueda.Trim(),
				iIdVendedor = _vendedorFiltro,
				iIdZona = _zonaFiltro,
				iDiaSemana = _diaFiltro,
				vchGiro = _giroFiltro == "TODOS" ? null : _giroFiltro,
				vchTendencia = string.IsNullOrWhiteSpace(_tendenciaFiltro) ? null : _tendenciaFiltro,
				vchOrden = _orden,
				iOffset = (_paginaActual - 1) * _pageSize,
				iPageSize = _pageSize
			};

			var res = await _main.PostGetGaleria(dto);
			if (res.Severity == SeverityTag.Error)
			{
				ShowSnake(res);
			}

			_resumen = _main.LstGaleria.FirstOrDefault(r => r.vchTipoRegistro == "RESUMEN");
			_catalogoVendedores = _main.LstGaleria.Where(r => r.vchTipoRegistro == "FILTRO_VENDEDOR").ToList();
			_catalogoZonas = _main.LstGaleria.Where(r => r.vchTipoRegistro == "FILTRO_ZONA").ToList();
			_catalogoGiros = _main.LstGaleria.Where(r => r.vchTipoRegistro == "FILTRO_GIRO").ToList();
			_clientes = _main.LstGaleria.Where(r => r.vchTipoRegistro == "CLIENTE").ToList();

			_cargando = false;
			StateHasChanged();
		}

		private async Task OnBusquedaChangedAsync(string valor)
		{
			_busqueda = valor ?? string.Empty;
			_paginaActual = 1;
			await CargarGaleriaAsync();
		}

		private async Task OnVendedorChangedAsync(int valor)
		{
			_vendedorFiltro = valor;
			_paginaActual = 1;
			await CargarGaleriaAsync();
		}

		private async Task OnDiaChangedAsync(int valor)
		{
			_diaFiltro = valor;
			_paginaActual = 1;
			await CargarGaleriaAsync();
		}

		private async Task OnGiroChangedAsync(string valor)
		{
			_giroFiltro = string.IsNullOrWhiteSpace(valor) ? "TODOS" : valor;
			_paginaActual = 1;
			await CargarGaleriaAsync();
		}

		private async Task OnZonaChangedAsync(int valor)
		{
			_zonaFiltro = valor;
			_paginaActual = 1;
			await CargarGaleriaAsync();
		}

		private async Task OnOrdenChangedAsync(string valor)
		{
			_orden = string.IsNullOrWhiteSpace(valor) ? "VENTA_DESC" : valor;
			_paginaActual = 1;
			await CargarGaleriaAsync();
		}

		private async Task SeleccionarTendenciaRapidaAsync(string clave)
		{
			_tendenciaFiltro = clave;
			if (string.IsNullOrEmpty(clave) && _giroFiltro == "SIN_GIRO")
			{
				_giroFiltro = "TODOS";
			}
			_paginaActual = 1;
			await CargarGaleriaAsync();
		}

		private async Task FiltrarSinGiroRapidoAsync()
		{
			_giroFiltro = _giroFiltro == "SIN_GIRO" ? "TODOS" : "SIN_GIRO";
			_paginaActual = 1;
			await CargarGaleriaAsync();
		}

		private async Task LimpiarFiltrosAsync()
		{
			_busqueda = string.Empty;
			_vendedorFiltro = 0;
			_zonaFiltro = 0;
			_diaFiltro = 0;
			_giroFiltro = "TODOS";
			_tendenciaFiltro = string.Empty;
			_orden = "VENTA_DESC";
			_paginaActual = 1;
			await CargarGaleriaAsync();
		}

		private async Task OnPaginaChangedAsync(int nuevaPagina)
		{
			if (nuevaPagina == _paginaActual) return;
			_paginaActual = nuevaPagina;
			await CargarGaleriaAsync();
		}

		private async Task OnPageSizeChangedAsync(int nuevoTamano)
		{
			_pageSize = nuevoTamano;
			_paginaActual = 1;
			await CargarGaleriaAsync();
		}

		private void AbrirExpedienteCliente(ClienteGaleriaRow cliente)
		{
			// Identidad en WorkspaceTab (EntityId e InicialesMovil), nunca dentro de Parameters
			var tab = new WorkspaceTab
			{
				Icono = Icons.Material.Rounded.Store,
				Text = cliente.vchNombre,
				InicialesMovil = WorkspaceTab.CalcularIniciales(cliente.vchNombre),
				TipoControl = typeof(ClienteExpedienteView),
				EntityId = $"cliente-{cliente.iIdCliente}",
				Parameters = new Dictionary<string, object>
				{
					["Main"] = new MainClientes(HttpService, ValidaServicioService),
					["DashboardApi"] = _dashboardApi,
					["iIdCliente"] = cliente.iIdCliente,
					["vchNombreInicial"] = cliente.vchNombre,
					["dtFechaInicioInicial"] = _fechaInicio,
					["dtFechaFinInicial"] = _fechaFin,
					["vchPeriodoInicial"] = _periodoClave
				}
			};
			WorkspaceService.AddComponenteTab(tab);
		}

		private static Color TendenciaColor(string clave) => clave switch
		{
			"CRECIMIENTO" => Color.Success,
			"ESTABLE" => Color.Info,
			"BAJANDO" => Color.Warning,
			"RIESGO" => Color.Error,
			"NUEVO" => Color.Primary,
			_ => Color.Default
		};

		private static string FormatearBadgeTendencia(ClienteGaleriaRow cli)
		{
			if (cli.bTienePeriodoPrevio)
			{
				var signo = cli.dcVariacionPct > 0 ? "+" : "";
				return $"{signo}{cli.dcVariacionPct:N1}%";
			}

			return cli.vchTendenciaEtiqueta;
		}

		private static string LetraDia(int dia) => dia switch
		{
			1 => "L",
			2 => "M",
			3 => "X",
			4 => "J",
			5 => "V",
			6 => "S",
			_ => "D"
		};

		private static string FormatWhatsAppUrl(string? telefono)
		{
			if (string.IsNullOrWhiteSpace(telefono)) return string.Empty;
			var digits = Regex.Replace(telefono, @"\D", "");
			if (digits.Length < 10) return string.Empty;
			if (digits.Length == 10) digits = "52" + digits;
			return $"https://wa.me/{digits}";
		}
	}
}
