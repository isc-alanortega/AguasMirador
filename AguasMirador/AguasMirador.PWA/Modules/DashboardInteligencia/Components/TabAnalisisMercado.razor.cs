using AguasMirador.PWA.Modules.DashboardInteligencia.Models;
using AguasMirador.PWA.Modules.DashboardInteligencia.Services;

using Microsoft.AspNetCore.Components;

using MudBlazor;

namespace AguasMirador.PWA.Modules.DashboardInteligencia.Components;

/// <summary>
/// Tab 2 mock: temporada, materias primas, cruce ventas/mermas y plan comercial.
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
    private readonly ChartOptions _chartOptions = new();

    /// <inheritdoc />
    protected override async Task OnParametersSetAsync()
    {
        // Carga diferida: el estudio de mercado no corre en cada segundo al abrir el módulo.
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

    private async Task CargarAsync(bool regenerar)
    {
        _cargando = true;
        try
        {
            _data = await MockService.GetAnalisisMercadoAsync(_horizonte, regenerar);
            _labelsSabores = _data.Sabores.Select(x => x.vchSabor).ToArray();
            // Solo litros en la gráfica; el % merma se lee en la lista inferior para no mezclar escalas.
            _seriesSabores =
            [
                new ChartSeries<double>
                {
                    Name = "Litros vendidos",
                    Data = _data.Sabores.Select(x => (double)x.dcLitrosVendidos).ToArray()
                }
            ];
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
}
