using AguasMirador.PWA.Modules.DashboardInteligencia.Components;
using AguasMirador.PWA.Modules.DashboardInteligencia.Models;
using AguasMirador.PWA.Modules.DashboardInteligencia.Services;
using AguasMirador.PWA.Modules.DistribuidoresRutas.Utiles;
using AguasMirador.PWA.Shared.Workspace;
using AguasMirador.Share.DtoModels.DistribuidoresRutas;
using AguasMirador.Share.Objects.DistribuidoresRutas;

using Microsoft.AspNetCore.Components;

using MudBlazor;

namespace AguasMirador.PWA.Modules.DistribuidoresRutas.Components;

/// <summary>
/// Sub-pestaña 3 del detalle de distribuidor: tabla buscable y filtrable de la cartera completa asignada.
/// Carga bajo demanda cuando el usuario abre esta pestaña o cambia el rango de fechas.
/// </summary>
public partial class TabCarteraClientes : ComponentBase
{
	private List<DistribuidorCarteraRow> _cartera = new();
	private bool _cargandoCartera;
	private string _busquedaCartera = string.Empty;
	private int _filtroZonaCartera;
	private string _filtroEstadoCartera = "TODOS";
	private string _ultimaLlaveCargada = string.Empty;

	[Inject]
	private IDialogService DialogService { get; set; } = default!;

	[Inject]
	private WorkspaceService WorkspaceService { get; set; } = default!;

	/// <summary>Servicio HTTP Engrama del módulo Distribuidores y Rutas.</summary>
	[Parameter, EditorRequired]
	public MainDistribuidoresRutas Main { get; set; } = default!;

	/// <summary>Servicio API del dashboard para abrir el diálogo de historial y tickets por cliente.</summary>
	[Parameter, EditorRequired]
	public DashboardApiService DashboardApi { get; set; } = default!;

	/// <summary>ID del distribuidor activo.</summary>
	[Parameter, EditorRequired]
	public int iIdUsuario { get; set; }

	/// <summary>Fecha inicial del periodo activo.</summary>
	[Parameter]
	public DateTime FechaInicio { get; set; } = DateTime.Today.AddDays(-29);

	/// <summary>Fecha final del periodo activo.</summary>
	[Parameter]
	public DateTime FechaFin { get; set; } = DateTime.Today;

	/// <summary>Versión incremental del filtro del padre para forzar recarga al pulsar Refrescar.</summary>
	[Parameter]
	public int FiltroVersion { get; set; }

	private IReadOnlyList<(int Id, string Nombre)> ZonasCartera =>
		_cartera
			.Where(c => c.iIdZona > 0)
			.GroupBy(c => c.iIdZona)
			.Select(g => (g.Key, g.First().vchZona))
			.OrderBy(z => z.vchZona)
			.ToList();

	private IReadOnlyList<DistribuidorCarteraRow> CarteraFiltrada =>
		_cartera.Where(c =>
			(_filtroZonaCartera == 0 || c.iIdZona == _filtroZonaCartera)
			&& (_filtroEstadoCartera == "TODOS" || string.Equals(c.vchEstadoCliente, _filtroEstadoCartera, StringComparison.OrdinalIgnoreCase))
			&& (string.IsNullOrWhiteSpace(_busquedaCartera)
				|| c.vchCliente.Contains(_busquedaCartera, StringComparison.OrdinalIgnoreCase)
				|| c.vchCodigo.Contains(_busquedaCartera, StringComparison.OrdinalIgnoreCase)
				|| c.vchEncargado.Contains(_busquedaCartera, StringComparison.OrdinalIgnoreCase)
				|| c.vchDireccion.Contains(_busquedaCartera, StringComparison.OrdinalIgnoreCase)
				|| c.vchZona.Contains(_busquedaCartera, StringComparison.OrdinalIgnoreCase)))
		.ToList();

	/// <inheritdoc />
	protected override async Task OnParametersSetAsync()
	{
		if (iIdUsuario <= 0) return;

		var llave = $"{iIdUsuario}|{FechaInicio:yyyyMMdd}|{FechaFin:yyyyMMdd}|{FiltroVersion}";
		if (_ultimaLlaveCargada != llave)
		{
			_ultimaLlaveCargada = llave;
			await CargarCarteraAsync();
		}
	}

	private async Task CargarCarteraAsync()
	{
		_cargandoCartera = true;
		StateHasChanged();

		try
		{
			await Main.PostGetCartera(new DtoGetDistribuidorCartera
			{
				iIdEmpresa = 1,
				iIdUsuario = iIdUsuario,
				dtFechaInicio = FechaInicio.Date,
				dtFechaFin = FechaFin.Date
			});
			_cartera = Main.LstCartera.ToList();
		}
		finally
		{
			_cargandoCartera = false;
			StateHasChanged();
		}
	}

	private void AbrirExpedienteCompleto(int iIdCliente, string nombreCliente)
	{
		WorkspaceService.RequestClienteExpediente(iIdCliente, nombreCliente);
	}

	private async Task AbrirHistorialClienteAsync(int iIdCliente, string nombreCliente)
	{
		var filtroModal = new FiltroDashboardMock
		{
			TipoPeriodo = TipoPeriodoDashboard.Personalizado,
			dtFechaInicio = DateTime.Today.AddDays(-90),
			dtFechaFin = DateTime.Today,
			vchEtiquetaPeriodo = "Últimos 90 días"
		};

		var parameters = new DialogParameters<ClienteDetalleDialog>
		{
			{ x => x.ApiService, DashboardApi },
			{ x => x.Filtro, filtroModal },
			{ x => x.iIdCliente, iIdCliente },
			{ x => x.vchCliente, nombreCliente }
		};

		await DialogService.ShowAsync<ClienteDetalleDialog>(
			nombreCliente,
			parameters,
			new DialogOptions { MaxWidth = MaxWidth.Medium, FullWidth = true, CloseButton = true });
	}

	private static Color ColorEstadoCliente(string estado) => estado switch
	{
		"Activo" or "Con venta" => Color.Success,
		"Por surtir" => Color.Warning,
		"En riesgo" or "Sin venta" or "Sin compras" => Color.Error,
		_ => Color.Default
	};

	private static string DescripcionEstadoCliente(string estado) => estado switch
	{
		"Activo" => "Activo: compró en los últimos 10 días (al corriente).",
		"Por surtir" => "Por surtir: lleva entre 11 y 21 días sin comprar; conviene visitarlo pronto.",
		"En riesgo" => "En riesgo: lleva más de 21 días sin comprar; atención prioritaria.",
		"Sin compras" => "Sin compras registradas en el historial.",
		_ => estado
	};
}
