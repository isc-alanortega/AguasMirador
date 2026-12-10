using AguasMirador.PWA.Modules.DashboardInteligencia.Models;
using AguasMirador.PWA.Modules.DashboardInteligencia.Services;

using Microsoft.AspNetCore.Components;

using MudBlazor;

namespace AguasMirador.PWA.Modules.DashboardInteligencia.Components;

/// <summary>
/// Tab 4: cartera real con filtro global; clic en cliente abre historial.
/// Pareto con paginación 20 en 20 y búsqueda por nombre (desde 4 caracteres).
/// </summary>
public partial class TabClientesCrecimiento : ComponentBase
{
    private const int MinCaracteresBusqueda = 4;
    private const int PageSizeBusqueda = 50;

    /// <summary>Servicio API del dashboard.</summary>
    [Parameter, EditorRequired]
    public DashboardApiService ApiService { get; set; } = default!;

    /// <summary>Filtro global.</summary>
    [Parameter, EditorRequired]
    public FiltroDashboardMock Filtro { get; set; } = new();

    /// <summary>Versión del filtro; al cambiar se recarga.</summary>
    [Parameter]
    public int FiltroVersion { get; set; }

    [Inject] private IDialogService DialogService { get; set; } = default!;

    private ClientesCrecimientoMock? _data;
    private bool _cargando;
    private bool _cargandoMas;
    private int _ultimaVersion = -1;

    /// <summary>Texto del buscador / autocomplete.</summary>
    private string _textoBusqueda = string.Empty;

    /// <summary>True cuando hay búsqueda activa (≥ 4 caracteres).</summary>
    private bool _modoBusqueda;

    /// <summary>Resultados filtrados por nombre (orden venta).</summary>
    private List<ClienteCrecimientoMock> _paretoBusqueda = new();

    private int _totalBusqueda;

    private bool _buscando;

    /// <summary>Filas visibles en la tabla Pareto (ranking o búsqueda).</summary>
    private IList<ClienteCrecimientoMock> ParetoVisible =>
        _modoBusqueda ? _paretoBusqueda : (_data?.ParetoTop20 ?? Array.Empty<ClienteCrecimientoMock>());

    private int ParetoTotalVisible =>
        _modoBusqueda ? _totalBusqueda : (_data?.iTotalPareto ?? 0);

    /// <inheritdoc />
    protected override async Task OnParametersSetAsync()
    {
        if (_ultimaVersion == FiltroVersion) return;
        _ultimaVersion = FiltroVersion;
        LimpiarBusqueda();
        await RecargarAsync();
    }

    private async Task RecargarAsync()
    {
        _cargando = true;
        try
        {
            _data = await ApiService.GetClientesCrecimientoAsync(Filtro);
        }
        finally
        {
            _cargando = false;
        }
    }

    /// <summary>
    /// Autocomplete MudBlazor: a partir de 4 caracteres consulta coincidencias y actualiza la tabla.
    /// Cada carácter adicional vuelve a filtrar la lista.
    /// </summary>
    private async Task<IEnumerable<ClienteCrecimientoMock>> BuscarClientesAutocompleteAsync(
        string value,
        CancellationToken token)
    {
        var texto = (value ?? string.Empty).Trim();
        _textoBusqueda = texto;

        if (texto.Length < MinCaracteresBusqueda)
        {
            LimpiarBusqueda();
            await InvokeAsync(StateHasChanged);
            return Array.Empty<ClienteCrecimientoMock>();
        }

        _buscando = true;
        try
        {
            var (filas, total) = await ApiService.GetClientesParetoPageAsync(
                Filtro,
                offset: 0,
                pageSize: PageSizeBusqueda,
                busqueda: texto,
                ct: token);

            if (token.IsCancellationRequested)
            {
                return Array.Empty<ClienteCrecimientoMock>();
            }

            _modoBusqueda = true;
            _paretoBusqueda = filas.ToList();
            _totalBusqueda = total;
            await InvokeAsync(StateHasChanged);
            return _paretoBusqueda;
        }
        finally
        {
            _buscando = false;
        }
    }

    /// <summary>Al elegir un sugerido del autocomplete, abre el detalle del cliente.</summary>
    private async Task OnClienteAutocompleteSeleccionado(ClienteCrecimientoMock? cliente)
    {
        if (cliente is null) return;
        await AbrirClienteAsync(cliente);
    }

    private void OnTextoBusquedaCambiado(string texto)
    {
        _textoBusqueda = texto ?? string.Empty;
        if (_textoBusqueda.Trim().Length < MinCaracteresBusqueda)
        {
            LimpiarBusqueda();
        }
    }

    private void LimpiarBusqueda()
    {
        _modoBusqueda = false;
        _paretoBusqueda = new List<ClienteCrecimientoMock>();
        _totalBusqueda = 0;
    }

    /// <summary>Append de la siguiente página Pareto (20 filas) en el mismo orden de venta.</summary>
    private async Task CargarMasParetoAsync()
    {
        if (_data is null || _cargandoMas || _modoBusqueda) return;
        if (_data.ParetoTop20.Count >= _data.iTotalPareto) return;

        _cargandoMas = true;
        try
        {
            var offset = _data.ParetoTop20.Count;
            var (filas, total) = await ApiService.GetClientesParetoPageAsync(Filtro, offset, 20);
            if (total > 0)
            {
                _data.iTotalPareto = total;
            }

            // Evita duplicados si el usuario reintenta la misma página.
            var ids = _data.ParetoTop20.Select(x => x.iIdCliente).ToHashSet();
            foreach (var fila in filas)
            {
                if (fila.iIdCliente > 0 && ids.Add(fila.iIdCliente))
                {
                    _data.ParetoTop20.Add(fila);
                }
            }
        }
        finally
        {
            _cargandoMas = false;
        }
    }

    private async Task AbrirClienteAsync(ClienteCrecimientoMock row)
    {
        if (row.iIdCliente <= 0) return;

        var parameters = new DialogParameters<ClienteDetalleDialog>
        {
            { x => x.ApiService, ApiService },
            { x => x.Filtro, Filtro },
            { x => x.iIdCliente, row.iIdCliente },
            { x => x.vchCliente, row.vchCliente }
        };
        var options = new DialogOptions
        {
            CloseOnEscapeKey = true,
            MaxWidth = MaxWidth.Large,
            FullWidth = true
        };
        await DialogService.ShowAsync<ClienteDetalleDialog>(row.vchCliente, parameters, options);
    }
}
