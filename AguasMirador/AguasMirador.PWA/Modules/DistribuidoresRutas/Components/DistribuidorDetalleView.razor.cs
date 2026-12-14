using AguasMirador.PWA.Modules.DashboardInteligencia.Services;
using AguasMirador.PWA.Modules.DashboardInteligencia.Utiles;
using AguasMirador.PWA.Modules.DistribuidoresRutas.Utiles;
using AguasMirador.PWA.Shared.Common;
using AguasMirador.PWA.Shared.Reportes;
using AguasMirador.PWA.Shared.Workspace;
using AguasMirador.Share.DtoModels.DistribuidoresRutas;
using AguasMirador.Share.DtoModels.Reportes;
using AguasMirador.Share.Objects.DistribuidoresRutas;

using EngramaCoreStandar.Servicios;

using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

using MudBlazor;

namespace AguasMirador.PWA.Modules.DistribuidoresRutas.Components;

/// <summary>
/// Contenedor principal de la pestaña de detalle de un distribuidor:
/// administra el encabezado, el filtro de fechas y las 3 sub-pestañas (General, Rutas y Mapa, Cartera de Clientes).
/// </summary>
public partial class DistribuidorDetalleView : EngramaComponent
{
	private DistribuidorPerfilRow? _perfil;
	private List<DistribuidorPerfilRow> _productos = new();
	private List<DistribuidorPerfilRow> _rutasHabituales = new();
	private List<DistribuidorPerfilRow> _jornadasReales = new();

	private bool _cargandoPerfil;
	private int _tabActiva;
	private int _filtroVersion = 1;
	private string _periodoClave = "30D";
	private DateTime? _fechaInicio = DateTime.Today.AddDays(-29);
	private DateTime? _fechaFin = DateTime.Today;
	private int _ultimoUsuarioCargado;

	[Inject]
	private IHttpService HttpService { get; set; } = default!;

	[Inject]
	private IValidaServicioService ValidaServicioService { get; set; } = default!;

	[Inject]
	private MockDashboardService MockDashboardService { get; set; } = default!;

	[Inject]
	private IJSRuntime JS { get; set; } = default!;

	[Inject]
	private IDialogService DialogService { get; set; } = default!;

	private MainReportes? _reportes;

	/// <summary>Servicio HTTP Engrama del módulo Distribuidores y Rutas.</summary>
	[Parameter, EditorRequired]
	public MainDistribuidoresRutas Main { get; set; } = default!;

	/// <summary>Servicio API del dashboard para reutilizar el diálogo de historial y tickets por cliente.</summary>
	[Parameter, EditorRequired]
	public DashboardApiService DashboardApi { get; set; } = default!;

	/// <summary>ID del distribuidor seleccionado.</summary>
	[Parameter, EditorRequired]
	public int iIdUsuario { get; set; }

	/// <summary>Fila resumen inicial del distribuidor para renderizado inmediato del encabezado.</summary>
	[Parameter]
	public DistribuidorResumenRow? DistribuidorInicial { get; set; }

	/// <summary>Catálogo completo de distribuidores para abrir otra pestaña sin volver al catálogo.</summary>
	[Parameter]
	public IReadOnlyList<DistribuidorResumenRow> TodosDistribuidores { get; set; } = Array.Empty<DistribuidorResumenRow>();

	/// <summary>Fecha inicial heredada del catálogo principal.</summary>
	[Parameter]
	public DateTime FechaInicioInicial { get; set; } = DateTime.Today.AddDays(-29);

	/// <summary>Fecha final heredada del catálogo principal.</summary>
	[Parameter]
	public DateTime FechaFinInicial { get; set; } = DateTime.Today;

	/// <summary>Clave de periodo heredada del catálogo principal.</summary>
	[Parameter]
	public string PeriodoInicial { get; set; } = "30D";

	private DateTime InicioEfectivo => (_fechaInicio ?? DateTime.Today.AddDays(-29)).Date;
	private DateTime FinEfectivo => (_fechaFin ?? DateTime.Today).Date;

	private string NombreVisible =>
		_perfil?.vchNombre ?? DistribuidorInicial?.vchNombre ?? "Distribuidor";

	private string InicialesDistribuidor =>
		WorkspaceTab.CalcularIniciales(NombreVisible);

	/// <inheritdoc />
	protected override async Task OnParametersSetAsync()
	{
		if (_ultimoUsuarioCargado != iIdUsuario && iIdUsuario > 0)
		{
			if (_ultimoUsuarioCargado == 0)
			{
				_periodoClave = string.IsNullOrWhiteSpace(PeriodoInicial) ? "30D" : PeriodoInicial;
				_fechaInicio = FechaInicioInicial;
				_fechaFin = FechaFinInicial;
			}

			_ultimoUsuarioCargado = iIdUsuario;
			_reportes ??= new MainReportes(HttpService, ValidaServicioService);
			RefreshToolbarMenu();
			await RecargarPerfilAsync();
		}
	}

	private void OnSubTabChanged(int index) => _tabActiva = index;

	private Variant PeriodoVariant(string clave) =>
		_periodoClave == clave ? Variant.Filled : Variant.Outlined;

	private async Task CambiarPeriodoAsync(string clave)
	{
		_periodoClave = clave;
		var hoy = DateTime.Today;
		switch (clave)
		{
			case "HOY":
				_fechaInicio = hoy;
				_fechaFin = hoy;
				break;
			case "SEMANA":
				var diff = ((int)hoy.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
				_fechaInicio = hoy.AddDays(-diff);
				_fechaFin = hoy;
				break;
			case "MES":
				_fechaInicio = new DateTime(hoy.Year, hoy.Month, 1);
				_fechaFin = hoy;
				break;
			case "30D":
				_fechaInicio = hoy.AddDays(-29);
				_fechaFin = hoy;
				break;
		}

		await RecargarPerfilAsync();
	}

	private async Task OnFechaInicioChangedAsync(DateTime? val)
	{
		_fechaInicio = val;
		if (_periodoClave == "RANGO") await RecargarPerfilAsync();
	}

	private async Task OnFechaFinChangedAsync(DateTime? val)
	{
		_fechaFin = val;
		if (_periodoClave == "RANGO") await RecargarPerfilAsync();
	}

	private async Task RecargarPerfilAsync()
	{
		_cargandoPerfil = true;
		StateHasChanged();

		try
		{
			var msg = await Main.PostGetPerfil(new DtoGetDistribuidorPerfil
			{
				iIdEmpresa = 1,
				iIdUsuario = iIdUsuario,
				dtFechaInicio = InicioEfectivo,
				dtFechaFin = FinEfectivo
			});

			if (!msg.bResult && !string.IsNullOrWhiteSpace(msg.vchMessage))
			{
				ShowSnake(msg);
			}

			_perfil = Main.LstPerfil.FirstOrDefault(x => x.vchTipoRegistro == "PERFIL");
			_productos = Main.LstPerfil.Where(x => x.vchTipoRegistro == "PRODUCTO").ToList();
			_rutasHabituales = Main.LstPerfil.Where(x => x.vchTipoRegistro == "RUTA_HABITUAL").ToList();
			_jornadasReales = Main.LstPerfil.Where(x => x.vchTipoRegistro == "JORNADA_REAL").ToList();
			_filtroVersion++;
		}
		finally
		{
			_cargandoPerfil = false;
			StateHasChanged();
		}
	}

	private void IrAlCatalogoTab()
	{
		var tab = new WorkspaceTab
		{
			Icono = Icons.Material.Rounded.LocalShipping,
			Text = "Distribuidores y Rutas",
			TipoControl = typeof(PageDistribuidoresRutas),
			EntityId = "distribuidores-rutas",
			Parameters = new Dictionary<string, object>
			{
				["Main"] = new MainDistribuidoresRutas(HttpService, ValidaServicioService),
				["DashboardApi"] = new DashboardApiService(
					new MainDashboardInteligencia(HttpService, ValidaServicioService),
					MockDashboardService)
			}
		};
		AgregarTab(tab);
	}

	private void AbrirOtroDistribuidorTab(int nuevoUsuarioId)
	{
		if (nuevoUsuarioId == iIdUsuario || nuevoUsuarioId <= 0) return;

		var target = TodosDistribuidores.FirstOrDefault(x => x.iIdUsuario == nuevoUsuarioId);
		var nombre = target?.vchNombre ?? $"Distribuidor {nuevoUsuarioId}";

		var tab = new WorkspaceTab
		{
			Icono = Icons.Material.Rounded.PersonPinCircle,
			Text = nombre,
			InicialesMovil = WorkspaceTab.CalcularIniciales(nombre),
			TipoControl = typeof(DistribuidorDetalleView),
			EntityId = $"distribuidor-{nuevoUsuarioId}",
			Parameters = new Dictionary<string, object>
			{
				["Main"] = new MainDistribuidoresRutas(HttpService, ValidaServicioService),
				["DashboardApi"] = new DashboardApiService(
					new MainDashboardInteligencia(HttpService, ValidaServicioService),
					MockDashboardService),
				["iIdUsuario"] = nuevoUsuarioId,
				["DistribuidorInicial"] = target!,
				["TodosDistribuidores"] = TodosDistribuidores,
				["FechaInicioInicial"] = InicioEfectivo,
				["FechaFinInicial"] = FinEfectivo,
				["PeriodoInicial"] = _periodoClave
			}
		};
		AgregarTab(tab);
	}

	/// <inheritdoc />
	protected override List<MenuItemModel> GetMenuItems() =>
		MainReportes.CrearBotonesBarraAcciones(
			this,
			() => (_reportes ??= new MainReportes(HttpService, ValidaServicioService))
				.DescargarEnUnClicAsync(ConstruirDtoReporte(), "PDF", JS, Loading, Snackbar),
			() => (_reportes ??= new MainReportes(HttpService, ValidaServicioService))
				.DescargarEnUnClicAsync(ConstruirDtoReporte(), "EXCEL", JS, Loading, Snackbar),
			() => MainReportes.AbrirDialogoCorreoAsync(DialogService, ConstruirDtoReporte(), $"Reporte de Distribuidor: {NombreVisible}"),
			$"Reporte y Hoja de Ruta de {NombreVisible}");

	private DtoGenerarReporte ConstruirDtoReporte() => new()
	{
		iIdEmpresa = 1,
		vchTipoReporte = "DISTRIBUIDOR_DETALLE",
		iIdVendedor = iIdUsuario,
		dtFechaInicio = InicioEfectivo,
		dtFechaFin = FinEfectivo
	};
}
