using AguasMirador.PWA.Modules.DashboardInteligencia.Models;
using AguasMirador.PWA.Modules.DashboardInteligencia.Services;

using Microsoft.AspNetCore.Components;

using MudBlazor;

namespace AguasMirador.PWA.Modules.DashboardInteligencia.Components;

/// <summary>Tab Estado General: KPIs, serie y alertas del filtro global.</summary>
public partial class TabEstadoGeneral : ComponentBase
{
    /// <summary>Servicio API del dashboard.</summary>
    [Parameter, EditorRequired]
    public DashboardApiService ApiService { get; set; } = default!;

    /// <summary>Filtro global de la página.</summary>
    [Parameter, EditorRequired]
    public FiltroDashboardMock Filtro { get; set; } = new();

    /// <summary>Versión del filtro; al cambiar se recarga.</summary>
    [Parameter]
    public int FiltroVersion { get; set; }

    private EstadoGeneralMock? _data;
    private bool _cargando;
    private int _ultimaVersion = -1;

    private List<ChartSeries<double>> _seriesChart = new();
    /// <summary>Todas las fechas (dd/MM) — el tooltip necesita el valor en cada punto.</summary>
    private string[] _xLabels = Array.Empty<string>();
    /// <summary>Índice del punto bajo el cursor (−1 = ninguno).</summary>
    private int _puntoActivo = -1;

    private readonly LineChartOptions _chartOptions = new()
    {
        ChartPalette = ["#F27A1A", "#C23B4A", "#D99B00", "#94A3B8"],
        ShowDataMarkers = true,
        XAxisLabelRotation = 35,
        YAxisFormat = "N0",
        TooltipTitleFormat = "{{X_VALUE}}",
        TooltipSubtitleFormat = "Venta $ {{Y_VALUE}}"
    };

    /// <inheritdoc />
    protected override async Task OnParametersSetAsync()
    {
        if (_ultimaVersion == FiltroVersion) return;
        _ultimaVersion = FiltroVersion;
        await RecargarAsync();
    }

    private int MinutosDesdeSync() =>
        _data is null ? 0 : Math.Max(0, (int)(DateTime.Now - _data.dtUltimaSyncHandy).TotalMinutes);

    private async Task AtenderAlertaAsync(int iIdAlerta)
    {
        await ApiService.AtenderAlertaAsync(iIdAlerta);
        await RecargarAsync();
    }

    private async Task RecargarAsync()
    {
        _cargando = true;
        _puntoActivo = -1;
        try
        {
            _data = await ApiService.GetEstadoGeneralAsync(Filtro);
            ArmarSerie();
        }
        finally
        {
            _cargando = false;
        }
    }

    private void ArmarSerie()
    {
        if (_data is null) return;

        var puntos = _data.SerieVentasDevoluciones;
        // Todas las fechas en ChartLabels: el tooltip usa {{X_VALUE}} por índice
        _xLabels = puntos
            .Select((x, i) => string.IsNullOrWhiteSpace(x.vchEtiqueta) ? $"#{i + 1}" : x.vchEtiqueta.Trim())
            .ToArray();

        _chartOptions.XAxisLabelRotation = _xLabels.Length > 10 ? 35 : 0;

        _seriesChart =
        [
            new ChartSeries<double>
            {
                Name = "Venta $",
                Data = puntos.Select(x => (double)x.mVenta).ToArray(),
                TooltipTitleFormat = "{{X_VALUE}}",
                TooltipSubtitleFormat = "Venta $ {{Y_VALUE}}",
                TooltipYValueFormat = "N0"
            }
        ];

        if (puntos.Any(x => x.mDevolucion != 0))
        {
            _seriesChart.Add(new ChartSeries<double>
            {
                Name = "Devolución $",
                Data = puntos.Select(x => (double)x.mDevolucion).ToArray(),
                TooltipTitleFormat = "{{X_VALUE}}",
                TooltipSubtitleFormat = "Devolución $ {{Y_VALUE}}",
                TooltipYValueFormat = "N0"
            });
        }

        if (puntos.Any(x => x.mMerma != 0))
        {
            _seriesChart.Add(new ChartSeries<double>
            {
                Name = "Merma $",
                Data = puntos.Select(x => (double)x.mMerma).ToArray(),
                TooltipTitleFormat = "{{X_VALUE}}",
                TooltipSubtitleFormat = "Merma $ {{Y_VALUE}}",
                TooltipYValueFormat = "N0"
            });
        }
    }

    /// <summary>Tooltip custom: fecha + monto, y marca el chip de abajo.</summary>
    private RenderFragment<ValueTuple<SvgPath, string>> TooltipSerie => context => builder =>
    {
        var path = context.Item1;
        var idx = path.Index;
        MarcarPunto(idx);

        var fecha = !string.IsNullOrWhiteSpace(path.LabelXValue)
            ? path.LabelXValue
            : (idx >= 0 && idx < _xLabels.Length ? _xLabels[idx] : "—");

        var monto = !string.IsNullOrWhiteSpace(path.LabelYValue)
            ? path.LabelYValue
            : (idx >= 0 && _data is not null && idx < _data.SerieVentasDevoluciones.Count
                ? _data.SerieVentasDevoluciones[idx].mVenta.ToString("N0")
                : "—");

        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "serie-tooltip");
        builder.OpenElement(2, "div");
        builder.AddAttribute(3, "class", "serie-tooltip-fecha");
        builder.AddContent(4, fecha);
        builder.CloseElement();
        builder.OpenElement(5, "div");
        builder.AddAttribute(6, "class", "serie-tooltip-monto");
        builder.AddContent(7, "$" + monto.TrimStart('$'));
        builder.CloseElement();
        builder.CloseElement();
    };

    private void MarcarPunto(int idx)
    {
        if (_puntoActivo == idx) return;
        _puntoActivo = idx;
        _ = InvokeAsync(StateHasChanged);
    }

    private void LimpiarPuntoActivo()
    {
        if (_puntoActivo < 0) return;
        _puntoActivo = -1;
    }

    private void ActivarChip(int idx) => MarcarPunto(idx);

    private static Color ColorSeveridad(string severidad) => severidad switch
    {
        "Alta" => Color.Error,
        "Media" => Color.Warning,
        _ => Color.Info
    };
}
