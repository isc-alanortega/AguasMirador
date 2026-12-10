using AguasMirador.PWA.Modules.DashboardInteligencia.Models;
using AguasMirador.PWA.Modules.DashboardInteligencia.Services;

using Microsoft.AspNetCore.Components;

using MudBlazor;

namespace AguasMirador.PWA.Modules.DashboardInteligencia.Components;

/// <summary>
/// Tab 5: bitácora IA. Mientras no haya AnalisisIACache, muestra estado vacío real.
/// </summary>
public partial class TabBitacoraIa : ComponentBase
{
    /// <summary>Servicio API del dashboard (Bitácora vacía hasta activar IA).</summary>
    [Parameter, EditorRequired]
    public DashboardApiService ApiService { get; set; } = default!;

    private BitacoraIaRecordsMock? _data;
    private bool _cargando;

    /// <inheritdoc />
    protected override async Task OnInitializedAsync() => await RecargarAsync();

    private async Task RecargarAsync()
    {
        _cargando = true;
        try
        {
            _data = await ApiService.GetBitacoraIaAsync();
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
