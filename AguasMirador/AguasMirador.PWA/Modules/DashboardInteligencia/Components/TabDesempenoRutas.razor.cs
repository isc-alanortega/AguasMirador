using AguasMirador.PWA.Modules.DashboardInteligencia.Models;
using AguasMirador.PWA.Modules.DashboardInteligencia.Services;

using Microsoft.AspNetCore.Components;

using MudBlazor;

namespace AguasMirador.PWA.Modules.DashboardInteligencia.Components;

/// <summary>
/// Tab 3 mock: ranking, meta, km, geocerca, motivos sin venta y coaching IA.
/// </summary>
public partial class TabDesempenoRutas : ComponentBase
{
    /// <summary>Servicio mock del dashboard.</summary>
    [Parameter, EditorRequired]
    public MockDashboardService MockService { get; set; } = default!;

    private FiltroDashboardMock _filtro = new();
    private DesempenoEquipoMock? _data;
    private CriterioRankingDesempeno _criterio = CriterioRankingDesempeno.MayorVenta;
    private bool _cargando;
    private DateTime? _fechaInicioUi;
    private DateTime? _fechaFinUi;

    /// <inheritdoc />
    protected override async Task OnInitializedAsync()
    {
        _filtro = MockService.ResolverPeriodo(TipoPeriodoDashboard.EstaSemana);
        _fechaInicioUi = _filtro.dtFechaInicio;
        _fechaFinUi = _filtro.dtFechaFin;
        await RecargarAsync();
    }

    private Variant ChipVariant(TipoPeriodoDashboard tipo) =>
        _filtro.TipoPeriodo == tipo ? Variant.Filled : Variant.Outlined;

    private async Task CambiarPeriodo(TipoPeriodoDashboard tipo)
    {
        var ruta = _filtro.iIdRuta;
        var vendedor = _filtro.iIdVendedor;
        _filtro = MockService.ResolverPeriodo(tipo, _fechaInicioUi, _fechaFinUi);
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
        _filtro = MockService.ResolverPeriodo(TipoPeriodoDashboard.Personalizado, _fechaInicioUi, _fechaFinUi);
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
            _data = await MockService.GetDesempenoAsync(_filtro, _criterio);
        }
        finally
        {
            _cargando = false;
        }
    }

    private static Color ColorSemaforo(string estatus) => estatus switch
    {
        "Sobresaliente" => Color.Success,
        "Requiere atención" => Color.Error,
        _ => Color.Info
    };
}
