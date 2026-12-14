using AguasMirador.PWA.Modules.DashboardInteligencia.Components;
using AguasMirador.PWA.Modules.DashboardInteligencia.Models;
using AguasMirador.PWA.Modules.DashboardInteligencia.Services;
using AguasMirador.PWA.Modules.DistribuidoresRutas.Utiles;
using AguasMirador.Share.DtoModels.DistribuidoresRutas;
using AguasMirador.Share.Objects.DistribuidoresRutas;

using Microsoft.AspNetCore.Components;

using MudBlazor;

namespace AguasMirador.PWA.Modules.DistribuidoresRutas.Components;

/// <summary>
/// Sub-pestaña 2 del detalle de distribuidor: selector de rutas habituales / corridas por fecha,
/// itinerario ordenado (#1..#N) y mapa interactivo Leaflet sincronizado.
/// </summary>
public partial class TabRutaDistribucion : ComponentBase
{
	private RutaMapaLeaflet? _mapaRef;
	private List<DistribuidorParadaRow> _itinerario = new();

	private bool _cargandoItinerario;
	private bool _modoReplay;
	private string _rutaSeleccionadaKey = string.Empty;
	private string _tituloRutaActiva = "Itinerario de ruta";
	private DateTime _fechaJornadaReplay = DateTime.Today;
	private int _clienteSeleccionadoId;
	private string _filtroItinerario = string.Empty;
	private int _ultimoUsuarioCargado;

	[Inject]
	private IDialogService DialogService { get; set; } = default!;

	/// <summary>Servicio HTTP Engrama del módulo Distribuidores y Rutas.</summary>
	[Parameter, EditorRequired]
	public MainDistribuidoresRutas Main { get; set; } = default!;

	/// <summary>Servicio API del dashboard para abrir el diálogo de historial y tickets por cliente.</summary>
	[Parameter, EditorRequired]
	public DashboardApiService DashboardApi { get; set; } = default!;

	/// <summary>ID del distribuidor activo.</summary>
	[Parameter, EditorRequired]
	public int iIdUsuario { get; set; }

	/// <summary>Total de clientes asignados al distribuidor para el botón "Todas".</summary>
	[Parameter]
	public int ClientesAsignadosTotal { get; set; }

	/// <summary>Rutas habituales detectadas por Zona × Día.</summary>
	[Parameter]
	public IReadOnlyList<DistribuidorPerfilRow> RutasHabituales { get; set; } = Array.Empty<DistribuidorPerfilRow>();

	/// <summary>Últimas corridas diarias reales ejecutadas por el distribuidor.</summary>
	[Parameter]
	public IReadOnlyList<DistribuidorPerfilRow> JornadasReales { get; set; } = Array.Empty<DistribuidorPerfilRow>();

	private DistribuidorPerfilRow? JornadaReplayActual =>
		JornadasReales.FirstOrDefault(j => j.dtFecha.Date == _fechaJornadaReplay.Date);

	private IReadOnlyList<DistribuidorParadaRow> ParadasFiltradas =>
		string.IsNullOrWhiteSpace(_filtroItinerario)
			? _itinerario
			: _itinerario.Where(p =>
				p.vchCliente.Contains(_filtroItinerario, StringComparison.OrdinalIgnoreCase)
				|| p.vchEncargado.Contains(_filtroItinerario, StringComparison.OrdinalIgnoreCase)
				|| p.vchGiro.Contains(_filtroItinerario, StringComparison.OrdinalIgnoreCase)
				|| p.vchZona.Contains(_filtroItinerario, StringComparison.OrdinalIgnoreCase)
				|| p.vchDireccion.Contains(_filtroItinerario, StringComparison.OrdinalIgnoreCase))
			.ToList();

	/// <inheritdoc />
	protected override async Task OnParametersSetAsync()
	{
		if (iIdUsuario <= 0) return;

		if (_ultimoUsuarioCargado != iIdUsuario)
		{
			_ultimoUsuarioCargado = iIdUsuario;
			_modoReplay = false;
			_clienteSeleccionadoId = 0;

			if (JornadasReales.Count > 0)
			{
				_fechaJornadaReplay = JornadasReales[0].dtFecha.Date;
			}

			if (RutasHabituales.Count > 0)
			{
				var r0 = RutasHabituales[0];
				await SeleccionarRutaHabitualAsync(r0.iIdZona, r0.iDiaSemana, r0.vchNombre);
			}
			else
			{
				await SeleccionarRutaHabitualAsync(0, 0, "Todas las rutas");
			}
		}
	}

	private async Task CambiarModoRutaAsync(bool replay)
	{
		if (_modoReplay == replay) return;
		_modoReplay = replay;
		_clienteSeleccionadoId = 0;

		if (_modoReplay)
		{
			if (JornadasReales.Count > 0)
			{
				_fechaJornadaReplay = JornadasReales[0].dtFecha.Date;
			}

			await CargarItinerarioReplayAsync();
		}
		else if (RutasHabituales.Count > 0)
		{
			var r0 = RutasHabituales[0];
			await SeleccionarRutaHabitualAsync(r0.iIdZona, r0.iDiaSemana, r0.vchNombre);
		}
		else
		{
			await SeleccionarRutaHabitualAsync(0, 0, "Todas las rutas");
		}
	}

	private async Task SeleccionarRutaHabitualAsync(int iIdZona, int iDiaSemana, string nombreRuta)
	{
		_rutaSeleccionadaKey = (iIdZona == 0 && iDiaSemana == 0) ? "TODAS" : $"{iIdZona}_{iDiaSemana}";
		_tituloRutaActiva = nombreRuta;
		_clienteSeleccionadoId = 0;

		_cargandoItinerario = true;
		StateHasChanged();

		try
		{
			await Main.PostGetItinerario(new DtoGetDistribuidorRutaItinerario
			{
				iIdEmpresa = 1,
				iIdUsuario = iIdUsuario,
				iIdZona = iIdZona,
				iDiaSemana = iDiaSemana,
				dtFechaJornada = null
			});
			_itinerario = Main.LstItinerario.ToList();
		}
		finally
		{
			_cargandoItinerario = false;
			StateHasChanged();
			if (_mapaRef is not null)
			{
				await _mapaRef.ActualizarMapaAsync();
			}
		}
	}

	private async Task OnCambiarFechaReplayAsync(DateTime fecha)
	{
		_fechaJornadaReplay = fecha.Date;
		await CargarItinerarioReplayAsync();
	}

	private async Task CargarItinerarioReplayAsync()
	{
		var j = JornadaReplayActual;
		_tituloRutaActiva = j is null
			? $"Corrida del {_fechaJornadaReplay:dd/MM/yyyy}"
			: $"Corrida {j.dtFecha:dd/MM/yyyy} ({j.vchDiaSemana} · {j.vchZona})";

		_cargandoItinerario = true;
		StateHasChanged();

		try
		{
			await Main.PostGetItinerario(new DtoGetDistribuidorRutaItinerario
			{
				iIdEmpresa = 1,
				iIdUsuario = iIdUsuario,
				iIdZona = 0,
				iDiaSemana = 0,
				dtFechaJornada = _fechaJornadaReplay
			});
			_itinerario = Main.LstItinerario.ToList();
		}
		finally
		{
			_cargandoItinerario = false;
			StateHasChanged();
			if (_mapaRef is not null)
			{
				await _mapaRef.ActualizarMapaAsync();
			}
		}
	}

	private async Task SeleccionarParadaEnListaAsync(DistribuidorParadaRow stop)
	{
		_clienteSeleccionadoId = stop.iIdCliente;
		StateHasChanged();

		if (_mapaRef is not null && stop.bTieneGps)
		{
			await _mapaRef.EnfocarClienteAsync(stop.iIdCliente);
		}
	}

	private void OnPinSeleccionadoEnMapa(int iIdCliente)
	{
		_clienteSeleccionadoId = iIdCliente;
		StateHasChanged();
	}

	private async Task OnAbrirHistorialDesdeMapaAsync(int iIdCliente)
	{
		var nombre = _itinerario.FirstOrDefault(x => x.iIdCliente == iIdCliente)?.vchCliente ?? "Cliente";
		await AbrirHistorialClienteAsync(iIdCliente, nombre);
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
		"Con venta" => "Visita efectiva con pedido cerrado ese día.",
		"Sin venta" => "Visita realizada ese día sin pedido.",
		_ => estado
	};

	private static bool EsTelefonoValido(string? raw)
	{
		if (string.IsNullOrWhiteSpace(raw)) return false;
		var digits = new string(raw.Where(char.IsDigit).ToArray());
		return digits.Length >= 10 && digits.Distinct().Count() > 1;
	}

	private static string? ObtenerLinkWhatsApp(string? raw)
	{
		if (!EsTelefonoValido(raw)) return null;
		var digits = new string(raw!.Where(char.IsDigit).ToArray());
		if (digits.Length == 10) digits = "52" + digits;
		return $"https://wa.me/{digits}";
	}
}
