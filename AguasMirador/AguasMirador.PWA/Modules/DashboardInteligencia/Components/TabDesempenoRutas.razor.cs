using AguasMirador.PWA.Modules.DashboardInteligencia.Models;
using AguasMirador.PWA.Modules.DashboardInteligencia.Services;

using Microsoft.AspNetCore.Components;

using MudBlazor;

namespace AguasMirador.PWA.Modules.DashboardInteligencia.Components;

/// <summary>
/// Tab 3: ranking de vendedores/rutas con el filtro global; clic abre detalle.
/// </summary>
public partial class TabDesempenoRutas : ComponentBase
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

    private DesempenoEquipoMock? _data;
    private CriterioRankingDesempeno _criterio = CriterioRankingDesempeno.MayorVenta;
    private bool _cargando;
    private int _ultimaVersion = -1;

    /// <inheritdoc />
    protected override async Task OnParametersSetAsync()
    {
        if (_ultimaVersion == FiltroVersion) return;
        _ultimaVersion = FiltroVersion;
        await RecargarAsync();
    }

    private async Task OnCriterioChanged(CriterioRankingDesempeno value)
    {
        _criterio = value;
        await RecargarAsync();
    }

    private async Task RecargarAsync()
    {
        _cargando = true;
        try
        {
            _data = await ApiService.GetDesempenoAsync(Filtro, _criterio);
        }
        finally
        {
            _cargando = false;
        }
    }

    private bool MostrarMeta => _data?.TablaDesempeno.Any(x => x.mMeta > 0) == true;

    private async Task AbrirRutaAsync(DesempenoVendedorMock row)
    {
        if (row.iIdVendedor <= 0 && row.iIdRuta <= 0) return;

        var parameters = new DialogParameters<RutaDetalleDialog>
        {
            { x => x.ApiService, ApiService },
            { x => x.Filtro, Filtro },
            { x => x.iIdRuta, row.iIdRuta },
            { x => x.iIdVendedor, row.iIdVendedor },
            { x => x.vchTitulo, $"{row.vchVendedor} · {row.vchRuta}" }
        };
        var options = new DialogOptions
        {
            CloseOnEscapeKey = true,
            MaxWidth = MaxWidth.Large,
            FullWidth = true
        };
        await DialogService.ShowAsync<RutaDetalleDialog>(row.vchVendedor, parameters, options);
    }

    /// <summary>Abre el desglose de clientes del motivo sin venta seleccionado.</summary>
    private async Task AbrirMotivoAsync(BarraComparativaMock barra)
    {
        if (string.IsNullOrWhiteSpace(barra.vchEtiqueta)) return;

        var parameters = new DialogParameters<MotivoSinVentaDetalleDialog>
        {
            { x => x.ApiService, ApiService },
            { x => x.Filtro, Filtro },
            { x => x.vchMotivo, barra.vchEtiqueta }
        };
        var options = new DialogOptions
        {
            CloseOnEscapeKey = true,
            MaxWidth = MaxWidth.Large,
            FullWidth = true
        };
        await DialogService.ShowAsync<MotivoSinVentaDetalleDialog>(barra.vchEtiqueta, parameters, options);
    }

    private static Color ColorSemaforo(string estatus) => estatus switch
    {
        "Sobresaliente" => Color.Success,
        "Requiere atención" => Color.Error,
        _ => Color.Info
    };
}
