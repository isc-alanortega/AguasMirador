using AguasMirador.PWA.Modules.DashboardInteligencia.Models;
using AguasMirador.PWA.Modules.DashboardInteligencia.Services;

using Microsoft.AspNetCore.Components;

using MudBlazor;

namespace AguasMirador.PWA.Modules.DashboardInteligencia.Components;

/// <summary>
/// Tab 2: sabor+presentación en unidades; usa el filtro global de la página.
/// </summary>
public partial class TabAnalisisMercado : ComponentBase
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

    private AnalisisMercadoMock? _data;
    private bool _cargando;
    private int _ultimaVersion = -1;

    private List<ChartSeries<double>> _seriesSabores = new();
    private string[] _labelsSabores = Array.Empty<string>();
    private readonly BarChartOptions _chartOptions = new()
    {
        ChartPalette = ["#F27A1A", "#C23B4A", "#5E9E28", "#D99B00", "#0284C7"],
        XAxisLabelRotation = 35
    };

    /// <inheritdoc />
    protected override async Task OnParametersSetAsync()
    {
        if (_ultimaVersion == FiltroVersion) return;
        _ultimaVersion = FiltroVersion;
        await CargarAsync();
    }

    private async Task CargarAsync()
    {
        _cargando = true;
        try
        {
            _data = await ApiService.GetAnalisisMercadoAsync(Filtro);
            // Etiqueta corta: sabor · presentación (máx ~12 barras legibles)
            var top = _data.Sabores.Take(12).ToList();
            _labelsSabores = top
                .Select(x => string.IsNullOrWhiteSpace(x.vchPresentacion)
                    ? x.vchSabor
                    : $"{x.vchSabor} {x.vchPresentacion}")
                .Select(l => l.Length > 18 ? l[..18] + "…" : l)
                .ToArray();
            _seriesSabores =
            [
                new ChartSeries<double>
                {
                    Name = "Unidades",
                    Data = top.Select(x => (double)x.dcLitrosVendidos).ToArray()
                }
            ];
        }
        finally
        {
            _cargando = false;
        }
    }

    private async Task AbrirProductoAsync(SaborRentabilidadMock s)
    {
        var parameters = new DialogParameters<ProductoDetalleDialog>
        {
            { x => x.ApiService, ApiService },
            { x => x.Filtro, Filtro },
            { x => x.vchSabor, s.vchSabor },
            { x => x.vchPresentacion, s.vchPresentacion }
        };
        var options = new DialogOptions
        {
            CloseOnEscapeKey = true,
            MaxWidth = MaxWidth.Large,
            FullWidth = true
        };
        await DialogService.ShowAsync<ProductoDetalleDialog>(
            $"{s.vchSabor} · {s.vchPresentacion}", parameters, options);
    }

    private static Color ColorTendencia(string tendencia) => tendencia switch
    {
        "Subiendo" => Color.Success,
        "Bajando" => Color.Error,
        "OK" => Color.Info,
        "Sin tipar" => Color.Info,
        _ => Color.Default
    };
}
