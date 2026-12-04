using AguasMirador.PWA.Modules.DashboardInteligencia.Models;
using AguasMirador.PWA.Modules.DashboardInteligencia.Services;

using Microsoft.AspNetCore.Components;

using MudBlazor;

namespace AguasMirador.PWA.Modules.DashboardInteligencia.Components;

/// <summary>
/// Tab 4 mock: activos/nuevos/riesgo, pareto, segmentos y cohortes de retención.
/// </summary>
public partial class TabClientesCrecimiento : ComponentBase
{
    /// <summary>Servicio mock del dashboard.</summary>
    [Parameter, EditorRequired]
    public MockDashboardService MockService { get; set; } = default!;

    private FiltroDashboardMock _filtro = new();
    private ClientesCrecimientoMock? _data;
    private bool _cargando;

    /// <inheritdoc />
    protected override async Task OnInitializedAsync()
    {
        _filtro = MockService.ResolverPeriodo(TipoPeriodoDashboard.EsteMes);
        await RecargarAsync();
    }

    private Variant ChipVariant(TipoPeriodoDashboard tipo) =>
        _filtro.TipoPeriodo == tipo ? Variant.Filled : Variant.Outlined;

    private async Task CambiarPeriodo(TipoPeriodoDashboard tipo)
    {
        _filtro = MockService.ResolverPeriodo(tipo);
        await RecargarAsync();
    }

    private async Task RecargarAsync()
    {
        _cargando = true;
        try
        {
            _data = await MockService.GetClientesCrecimientoAsync(_filtro);
        }
        finally
        {
            _cargando = false;
        }
    }
}
