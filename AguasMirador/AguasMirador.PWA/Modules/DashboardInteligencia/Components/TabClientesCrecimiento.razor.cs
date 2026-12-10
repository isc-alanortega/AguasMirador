using AguasMirador.PWA.Modules.DashboardInteligencia.Models;
using AguasMirador.PWA.Modules.DashboardInteligencia.Services;

using Microsoft.AspNetCore.Components;

using MudBlazor;

namespace AguasMirador.PWA.Modules.DashboardInteligencia.Components;

/// <summary>
/// Tab 4: cartera real con filtro global; clic en cliente abre historial.
/// </summary>
public partial class TabClientesCrecimiento : ComponentBase
{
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
    private int _ultimaVersion = -1;

    /// <inheritdoc />
    protected override async Task OnParametersSetAsync()
    {
        if (_ultimaVersion == FiltroVersion) return;
        _ultimaVersion = FiltroVersion;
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
