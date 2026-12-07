using AguasMirador.PWA.Modules.DashboardInteligencia.Models;
using AguasMirador.PWA.Modules.DashboardInteligencia.Services;

using Microsoft.AspNetCore.Components;

using MudBlazor;

namespace AguasMirador.PWA.Modules.DashboardInteligencia.Components;

/// <summary>
/// Tab 1 mock: termómetro ejecutivo con KPIs profesionales, frescura Handy y alertas atendibles.
/// </summary>
public partial class TabEstadoGeneral : ComponentBase
{
    /// <summary>Servicio API del dashboard inyectado desde la página contenedora.</summary>
    [Parameter, EditorRequired]
    public DashboardApiService ApiService { get; set; } = default!;

    private FiltroDashboardMock _filtro = new();
    private EstadoGeneralMock? _data;
    private bool _cargando;
    private DateTime? _fechaInicioUi;
    private DateTime? _fechaFinUi;

    private List<ChartSeries<double>> _seriesChart = new();
    private string[] _xLabels = Array.Empty<string>();
    // Paleta de serie alineada con El Mirador (Naranja venta, Jamaica devolución, Rompope merma, Gris anterior)
    private readonly ChartOptions _chartOptions = new()
    {
        ChartPalette = ["#F27A1A", "#C23B4A", "#D99B00", "#94A3B8"]
    };

    /// <inheritdoc />
    protected override async Task OnInitializedAsync()
    {
        _filtro = ApiService.ResolverPeriodo(TipoPeriodoDashboard.Hoy);
        _fechaInicioUi = _filtro.dtFechaInicio;
        _fechaFinUi = _filtro.dtFechaFin;
        await RecargarAsync();
    }

    private Variant ChipVariant(TipoPeriodoDashboard tipo) =>
        _filtro.TipoPeriodo == tipo ? Variant.Filled : Variant.Outlined;

    private int MinutosDesdeSync() =>
        _data is null ? 0 : Math.Max(0, (int)(DateTime.Now - _data.dtUltimaSyncHandy).TotalMinutes);

    private async Task CambiarPeriodo(TipoPeriodoDashboard tipo)
    {
        var ruta = _filtro.iIdRuta;
        var vendedor = _filtro.iIdVendedor;
        _filtro = ApiService.ResolverPeriodo(tipo, _fechaInicioUi, _fechaFinUi);
        _filtro.iIdRuta = ruta;
        _filtro.iIdVendedor = vendedor;
        await RecargarAsync();
    }

    private async Task OnInicioChanged(DateTime? value)
    {
        _fechaInicioUi = value;
        if (_filtro.TipoPeriodo == TipoPeriodoDashboard.Personalizado)
        {
            await SyncPersonalizadoAsync();
        }
    }

    private async Task OnFinChanged(DateTime? value)
    {
        _fechaFinUi = value;
        if (_filtro.TipoPeriodo == TipoPeriodoDashboard.Personalizado)
        {
            await SyncPersonalizadoAsync();
        }
    }

    private async Task SyncPersonalizadoAsync()
    {
        var ruta = _filtro.iIdRuta;
        var vendedor = _filtro.iIdVendedor;
        _filtro = ApiService.ResolverPeriodo(TipoPeriodoDashboard.Personalizado, _fechaInicioUi, _fechaFinUi);
        _filtro.iIdRuta = ruta;
        _filtro.iIdVendedor = vendedor;
        await RecargarAsync();
    }

    private async Task OnRutaChanged(int value)
    {
        _filtro.iIdRuta = value;
        await RecargarAsync();
    }

    private async Task OnVendedorChanged(int value)
    {
        _filtro.iIdVendedor = value;
        await RecargarAsync();
    }

    private async Task AtenderAlertaAsync(int iIdAlerta)
    {
        await ApiService.AtenderAlertaAsync(iIdAlerta);
        await RecargarAsync();
    }

    private async Task RecargarAsync()
    {
        _cargando = true;
        try
        {
            var ruta = _filtro.iIdRuta;
            var vendedor = _filtro.iIdVendedor;
            _filtro = ApiService.ResolverPeriodo(_filtro.TipoPeriodo, _fechaInicioUi, _fechaFinUi);
            _filtro.iIdRuta = ruta;
            _filtro.iIdVendedor = vendedor;

            _data = await ApiService.GetEstadoGeneralAsync(_filtro);
            ArmarSerie();
        }
        finally
        {
            _cargando = false;
        }
    }

    private void ArmarSerie()
    {
        if (_data is null)
        {
            return;
        }

        _xLabels = _data.SerieVentasDevoluciones.Select(x => x.vchEtiqueta).ToArray();
        _seriesChart =
        [
            new ChartSeries<double>
            {
                Name = "Venta",
                Data = _data.SerieVentasDevoluciones.Select(x => (double)x.mVenta).ToArray()
            },
            new ChartSeries<double>
            {
                Name = "Devolución",
                Data = _data.SerieVentasDevoluciones.Select(x => (double)x.mDevolucion).ToArray()
            },
            new ChartSeries<double>
            {
                Name = "Merma",
                Data = _data.SerieVentasDevoluciones.Select(x => (double)x.mMerma).ToArray()
            },
            new ChartSeries<double>
            {
                Name = "Periodo anterior",
                Data = _data.SerieVentasDevoluciones.Select(x => (double)x.mPeriodoAnterior).ToArray()
            }
        ];
    }

    private static Color ColorSeveridad(string severidad) => severidad switch
    {
        "Alta" => Color.Error,
        "Media" => Color.Warning,
        _ => Color.Info
    };
}
