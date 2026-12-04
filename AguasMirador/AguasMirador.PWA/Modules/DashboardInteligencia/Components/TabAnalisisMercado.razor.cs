using AguasMirador.PWA.Modules.DashboardInteligencia.Models;
using AguasMirador.PWA.Modules.DashboardInteligencia.Services;

using Microsoft.AspNetCore.Components;

using MudBlazor;

namespace AguasMirador.PWA.Modules.DashboardInteligencia.Components;

/// <summary>
/// Tab 2 mock: temporada, insumos, pronóstico 7 días, plan accionable e historial de estudios.
/// </summary>
public partial class TabAnalisisMercado : ComponentBase
{
    /// <summary>Servicio mock del dashboard.</summary>
    [Parameter, EditorRequired]
    public MockDashboardService MockService { get; set; } = default!;

    private AnalisisMercadoMock? _data;
    private HorizonteMercado _horizonte = HorizonteMercado.Ultimos30Dias;
    private bool _cargando;
    private bool _yaCargado;

    private List<ChartSeries<double>> _seriesSabores = new();
    private string[] _labelsSabores = Array.Empty<string>();
    private List<ChartSeries<double>> _seriesInsumos = new();
    private string[] _labelsInsumos = Array.Empty<string>();
    private readonly ChartOptions _chartOptions = new();

    /// <inheritdoc />
    protected override async Task OnParametersSetAsync()
    {
        if (!_yaCargado)
        {
            _yaCargado = true;
            await CargarAsync(regenerar: false);
        }
    }

    private async Task OnHorizonteChanged(HorizonteMercado value)
    {
        _horizonte = value;
        await CargarAsync(regenerar: false);
    }

    private async Task RegenerarEstudioAsync() => await CargarAsync(regenerar: true);

    private async Task CambiarEstadoAsync(int iId, EstadoRecomendacionMock estado)
    {
        await MockService.CambiarEstadoAccionAsync(iId, estado);
        await CargarAsync(regenerar: false);
    }

    private async Task CargarAsync(bool regenerar)
    {
        _cargando = true;
        try
        {
            _data = await MockService.GetAnalisisMercadoAsync(_horizonte, regenerar);
            _labelsSabores = _data.Sabores.Select(x => x.vchSabor).ToArray();
            _seriesSabores =
            [
                new ChartSeries<double>
                {
                    Name = "Litros vendidos",
                    Data = _data.Sabores.Select(x => (double)x.dcLitrosVendidos).ToArray()
                }
            ];

            _labelsInsumos = _data.PreciosInsumo
                .Select(x => x.vchEtiquetaFecha)
                .Distinct()
                .ToArray();

            _seriesInsumos = _data.PreciosInsumo
                .GroupBy(x => x.vchInsumo)
                .Select(g => new ChartSeries<double>
                {
                    Name = g.Key,
                    Data = _labelsInsumos
                        .Select(fecha => (double)(g.FirstOrDefault(p => p.vchEtiquetaFecha == fecha)?.mPrecio ?? 0))
                        .ToArray()
                })
                .ToList();
        }
        finally
        {
            _cargando = false;
        }
    }

    private static Color ColorTendencia(string tendencia) => tendencia switch
    {
        "Subiendo" => Color.Success,
        "Bajando" => Color.Error,
        _ => Color.Default
    };

    private static Color ColorSeveridad(string severidad) => severidad switch
    {
        "Alta" => Color.Error,
        "Media" => Color.Warning,
        _ => Color.Info
    };

    private static Color ColorEstado(EstadoRecomendacionMock estado) => estado switch
    {
        EstadoRecomendacionMock.Aprobada => Color.Success,
        EstadoRecomendacionMock.Ejecutada => Color.Info,
        EstadoRecomendacionMock.Descartada => Color.Default,
        _ => Color.Warning
    };
}
