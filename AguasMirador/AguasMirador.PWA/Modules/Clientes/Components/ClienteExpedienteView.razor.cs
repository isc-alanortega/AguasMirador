using EngramaCoreStandar.Dapper.Results;
using EngramaCoreStandar.Servicios;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;

using AguasMirador.PWA.Modules.Clientes.Utiles;
using AguasMirador.PWA.Modules.DashboardInteligencia.Services;
using AguasMirador.PWA.Modules.DashboardInteligencia.Utiles;
using AguasMirador.PWA.Modules.DistribuidoresRutas.Components;
using AguasMirador.PWA.Modules.DistribuidoresRutas.Utiles;
using AguasMirador.PWA.Shared.Common;
using AguasMirador.PWA.Shared.Reportes;
using AguasMirador.PWA.Shared.Workspace;
using AguasMirador.Share.DtoModels.Clientes;
using AguasMirador.Share.DtoModels.Reportes;
using AguasMirador.Share.Objects.Clientes;

namespace AguasMirador.PWA.Modules.Clientes.Components
{
	/// <summary>
	/// Contenedor del Expediente Completo del Cliente abierto en su propia pestaña de Workspace,
	/// organizado en 3 sub-tabs modulares: General y Mapa, Estadísticas y Tendencia, y Sabores e Historial.
	/// </summary>
	public partial class ClienteExpedienteView : EngramaComponent
	{
		[Inject] private IHttpService HttpService { get; set; } = default!;
		[Inject] private IValidaServicioService ValidaServicioService { get; set; } = default!;
		[Inject] private MockDashboardService MockDashboardService { get; set; } = default!;
		[Inject] private IJSRuntime JS { get; set; } = default!;
		[Inject] private IDialogService DialogService { get; set; } = default!;

		[Parameter] public MainClientes? Main { get; set; }
		[Parameter] public DashboardApiService? DashboardApi { get; set; }
		[Parameter] public int iIdCliente { get; set; }
		[Parameter] public string vchNombreInicial { get; set; } = string.Empty;
		[Parameter] public DateTime dtFechaInicioInicial { get; set; } = DateTime.Today.AddDays(-29);
		[Parameter] public DateTime dtFechaFinInicial { get; set; } = DateTime.Today;
		[Parameter] public string vchPeriodoInicial { get; set; } = "30D";

		private MainClientes _main = default!;
		private MainReportes _reportes = default!;
		private DashboardApiService _dashboardApi = default!;

		private int _tabActivo;
		private bool _cargandoFicha = true;
		private ClienteExpedienteRow? _ficha;
		private List<ClienteExpedienteRow> _diasSemana = new();
		private List<ClienteExpedienteRow> _motivosVisita = new();
		private List<string> _catalogoGiros = new();

		private string NombreVisible =>
			!string.IsNullOrWhiteSpace(_ficha?.vchNombre)
				? _ficha!.vchNombre
				: (!string.IsNullOrWhiteSpace(vchNombreInicial) ? vchNombreInicial : $"Cliente #{iIdCliente}");

		/// <inheritdoc />
		protected override async Task OnInitializedAsync()
		{
			_main = Main ?? new MainClientes(HttpService, ValidaServicioService);
			_reportes = new MainReportes(HttpService, ValidaServicioService);
			_dashboardApi = DashboardApi ?? new DashboardApiService(
				new MainDashboardInteligencia(HttpService, ValidaServicioService),
				MockDashboardService);

			RefreshToolbarMenu();
			await CargarExpedienteAsync();
		}

		/// <inheritdoc />
		protected override List<MenuItemModel> GetMenuItems() =>
			MainReportes.CrearBotonesBarraAcciones(
				this,
				() => _reportes.DescargarEnUnClicAsync(ConstruirDtoReporte(), "PDF", JS, Loading, Snackbar),
				() => _reportes.DescargarEnUnClicAsync(ConstruirDtoReporte(), "EXCEL", JS, Loading, Snackbar),
				() => MainReportes.AbrirDialogoCorreoAsync(DialogService, ConstruirDtoReporte(), $"Expediente: {NombreVisible}", _ficha?.vchEmail),
				$"Expediente de {NombreVisible}");

		private DtoGenerarReporte ConstruirDtoReporte() => new()
		{
			iIdEmpresa = 1,
			vchTipoReporte = "CLIENTE_EXPEDIENTE",
			iIdCliente = iIdCliente,
			dtFechaInicio = dtFechaInicioInicial,
			dtFechaFin = dtFechaFinInicial,
			vchAgrupacion = "SEMANA",
			bHistorico = vchPeriodoInicial == "HIST"
		};

		private async Task CargarExpedienteAsync()
		{
			_cargandoFicha = true;
			StateHasChanged();

			var res = await _main.PostGetExpediente(new DtoGetClienteExpediente
			{
				iIdEmpresa = 1,
				iIdCliente = iIdCliente,
				dtFechaInicio = dtFechaInicioInicial,
				dtFechaFin = dtFechaFinInicial
			});

			if (res.Severity == SeverityTag.Error)
			{
				ShowSnake(res);
			}

			_ficha = _main.LstExpediente.FirstOrDefault(r => r.vchTipoRegistro == "FICHA");
			_diasSemana = _main.LstExpediente.Where(r => r.vchTipoRegistro == "DIA_SEMANA").OrderBy(r => r.iDiaSemana).ToList();
			_motivosVisita = _main.LstExpediente.Where(r => r.vchTipoRegistro == "MOTIVO_VISITA").ToList();
			_catalogoGiros = _main.LstExpediente
				.Where(r => r.vchTipoRegistro == "GIRO_CATALOGO" && !string.IsNullOrWhiteSpace(r.vchEtiqueta))
				.Select(r => r.vchEtiqueta)
				.ToList();

			_cargandoFicha = false;
			StateHasChanged();
		}

		private async Task GuardarGiroClienteAsync(string nuevoGiro)
		{
			var res = await _main.PostSaveGiro(new DtoSaveClienteGiro
			{
				iIdEmpresa = 1,
				iIdCliente = iIdCliente,
				vchGiro = nuevoGiro,
				vchCanal = "HORECA"
			});

			ShowSnake(res);

			if (_ficha is not null && _main.UltimoGiroGuardado is not null)
			{
				_ficha.vchGiro = _main.UltimoGiroGuardado.vchGiro;
				_ficha.bTieneGiroManual = _main.UltimoGiroGuardado.bTieneGiroManual;
				if (!string.IsNullOrWhiteSpace(_ficha.vchGiro)
					&& _ficha.vchGiro != "Sin giro"
					&& !_catalogoGiros.Contains(_ficha.vchGiro, StringComparer.OrdinalIgnoreCase))
				{
					_catalogoGiros.Add(_ficha.vchGiro);
				}
				StateHasChanged();
			}
		}

		private void OnSubTabChanged(int index)
		{
			_tabActivo = index;
		}

		private void IrAGaleriaClientes()
		{
			WorkspaceService.RequestClientes();
		}

		private void CerrarPestana()
		{
			WorkspaceService.SetCloseCurrentTab(false);
		}

		private void AbrirDistribuidorEnTab((int IdUsuario, string Nombre) dist)
		{
			if (dist.IdUsuario <= 0) return;

			var tab = new WorkspaceTab
			{
				Icono = Icons.Material.Rounded.PersonPinCircle,
				Text = dist.Nombre,
				InicialesMovil = WorkspaceTab.CalcularIniciales(dist.Nombre),
				TipoControl = typeof(DistribuidorDetalleView),
				EntityId = $"distribuidor-{dist.IdUsuario}",
				Parameters = new Dictionary<string, object>
				{
					["Main"] = new MainDistribuidoresRutas(HttpService, ValidaServicioService),
					["DashboardApi"] = _dashboardApi,
					["iIdUsuario"] = dist.IdUsuario,
					["DistribuidorInicial"] = new AguasMirador.Share.Objects.DistribuidoresRutas.DistribuidorResumenRow
					{
						iIdUsuario = dist.IdUsuario,
						vchNombre = dist.Nombre,
						bActivo = true
					},
					["PeriodoInicial"] = "30D",
					["FechaInicioInicial"] = dtFechaInicioInicial,
					["FechaFinInicial"] = dtFechaFinInicial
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
	}
}
