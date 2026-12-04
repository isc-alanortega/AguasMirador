using AguasMirador.PWA.Modules.DashboardInteligencia.Models;
using AguasMirador.PWA.Modules.DashboardInteligencia.Services;

using Microsoft.AspNetCore.Components;

using MudBlazor;

namespace AguasMirador.PWA.Modules.DashboardInteligencia.Components;

/// <summary>
/// Tab 5 mock: historial de análisis IA, impacto de recomendaciones y récords.
/// </summary>
public partial class TabBitacoraIa : ComponentBase
{
    /// <summary>Servicio mock del dashboard.</summary>
    [Parameter, EditorRequired]
    public MockDashboardService MockService { get; set; } = default!;

    private BitacoraIaRecordsMock? _data;
    private bool _cargando;

    /// <inheritdoc />
    protected override async Task OnInitializedAsync() => await RecargarAsync();

    private async Task MarcarUtilAsync(int iIdAnalisis, bool util)
    {
        await MockService.MarcarAnalisisUtilAsync(iIdAnalisis, util);
        await RecargarAsync();
    }

    private async Task RecargarAsync()
    {
        _cargando = true;
        try
        {
            _data = await MockService.GetBitacoraIaAsync();
        }
        finally
        {
            _cargando = false;
        }
    }

    private static Color ColorEstado(EstadoRecomendacionMock estado) => estado switch
    {
        EstadoRecomendacionMock.Aprobada => Color.Success,
        EstadoRecomendacionMock.Ejecutada => Color.Info,
        EstadoRecomendacionMock.Descartada => Color.Default,
        _ => Color.Warning
    };
}
