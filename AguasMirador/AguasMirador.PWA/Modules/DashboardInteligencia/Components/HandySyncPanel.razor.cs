using Microsoft.AspNetCore.Components;

using EngramaCoreStandar.Dapper.Results;

using AguasMirador.PWA.Modules.DashboardInteligencia.Utiles;
using AguasMirador.PWA.Shared.Common;
using AguasMirador.Share.DtoModels.HandySync;

namespace AguasMirador.PWA.Modules.DashboardInteligencia.Components;

/// <summary>
/// Panel de sincronización Handy: API key, auto-sync, backfill y disparo de sync inmediata.
/// Los mensajes de la API se muestran con <c>ShowSnake</c> (hereda de EngramaComponent).
/// </summary>
public partial class HandySyncPanel : EngramaComponent
{
    /// <summary>Main* de Handy creado en Index (mismo patrón que MainTest).</summary>
    [Parameter, EditorRequired]
    public MainHandySync Handy { get; set; } = default!;

    /// <summary>Se dispara tras una sincronización exitosa para que el dashboard pueda recargar.</summary>
    [Parameter]
    public EventCallback OnSincronizado { get; set; }

    private string _apiKey = string.Empty;
    private bool _autoSync = true;
    private int _backfillDias = 90;
    private bool _cargandoEstado;
    private bool _guardando;
    private bool _sincronizando;
    private bool _fullBackfillEnCurso;

    private bool Ocupado => _cargandoEstado || _guardando || _sincronizando;

    /// <inheritdoc />
    protected override async Task OnInitializedAsync()
    {
        _cargandoEstado = true;
        try
        {
            ShowSnake(await Handy.PostGetEstado());
            AplicarEstado();
        }
        finally
        {
            _cargandoEstado = false;
        }
    }

    /// <summary>Copia auto-sync y backfill del estado del servidor a los controles del formulario.</summary>
    private void AplicarEstado()
    {
        if (Handy.Estado is null)
        {
            return;
        }

        _autoSync = Handy.Estado.bAutoSync;
        if (Handy.Estado.iBackfillDias > 0)
        {
            _backfillDias = Handy.Estado.iBackfillDias;
        }
    }

    private async Task GuardarApiKeyAsync()
    {
        // PostSaveApiKey recibe el token completo en cada guardado; la UI nunca lo recibe de vuelta (solo enmascarado)
        if (string.IsNullOrWhiteSpace(_apiKey))
        {
            ShowSnake(new SeverityMessage(false, "Captura la API key de Handy para guardarla.", SeverityTag.Warning));
            return;
        }

        _guardando = true;
        try
        {
            var model = new DtoSaveHandyApiKey
            {
                vchApiKey = _apiKey.Trim(),
                bAutoSync = _autoSync,
                iBackfillDias = Math.Max(1, _backfillDias)
            };

            var result = await Handy.PostSaveApiKey(model);
            ShowSnake(result);
            if (result.bResult)
            {
                // El secreto no debe quedar en memoria del formulario
                _apiKey = string.Empty;
                ShowSnake(await Handy.PostGetEstado());
                AplicarEstado();
            }
        }
        finally
        {
            _guardando = false;
        }
    }

    private async Task SincronizarAsync(bool fullBackfill)
    {
        _sincronizando = true;
        _fullBackfillEnCurso = fullBackfill;
        try
        {
            var result = await Handy.PostSyncNow(fullBackfill);
            ShowSnake(result);

            // En éxito el mensaje útil viaja en el resultado de la sync (la validación suele venir vacía)
            if (result.bResult && string.IsNullOrWhiteSpace(result.vchMessage) && Handy.UltimoResultado is { } r)
            {
                ShowSnake(new SeverityMessage(true, r.vchMessage, SeverityTag.Info));
            }

            // Refresca conteos y última sync aun si hubo errores parciales
            await Handy.PostGetEstado();

            if (result.bResult)
            {
                await OnSincronizado.InvokeAsync();
            }
        }
        finally
        {
            _sincronizando = false;
            _fullBackfillEnCurso = false;
        }
    }
}
