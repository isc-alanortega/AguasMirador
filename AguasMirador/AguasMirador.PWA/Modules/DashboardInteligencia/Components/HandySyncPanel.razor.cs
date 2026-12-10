using Microsoft.AspNetCore.Components;

using EngramaCoreStandar.Dapper.Results;

using AguasMirador.PWA.Modules.DashboardInteligencia.Utiles;
using AguasMirador.PWA.Shared.Common;
using AguasMirador.Share.DtoModels.HandySync;

using MudBlazor;

namespace AguasMirador.PWA.Modules.DashboardInteligencia.Components;

/// <summary>
/// Panel de sincronización Handy: API key, auto-sync, backfill y disparo de sync inmediata.
/// Los mensajes de la API se muestran con <c>ShowSnake</c> (hereda de EngramaComponent).
/// </summary>
public partial class HandySyncPanel : EngramaComponent, IDisposable
{
    /// <summary>Main* de Handy creado en Index (mismo patrón que MainTest).</summary>
    [Parameter, EditorRequired]
    public MainHandySync Handy { get; set; } = default!;

    /// <summary>Se dispara tras una sincronización exitosa para que el dashboard pueda recargar.</summary>
    [Parameter]
    public EventCallback OnSincronizado { get; set; }

    private string _apiKey = string.Empty;
    private bool _autoSync = true;
    private int _backfillDias = 400;
    private bool _cargandoEstado;
    private bool _guardando;
    private bool _sincronizando;
    private bool _probeando;
    private bool _fullBackfillEnCurso;
    private bool _pollActivo;
    private CancellationTokenSource? _pollCts;

    private bool Ocupado => _cargandoEstado || _guardando || _sincronizando || _probeando
        || (Handy.Estado?.bSyncEnCurso ?? false)
        || (Handy.ProbeEstado?.bProbeEnCurso ?? false);

    /// <inheritdoc />
    protected override async Task OnInitializedAsync()
    {
        _cargandoEstado = true;
        try
        {
            ShowSnake(await Handy.PostGetEstado());
            await Handy.PostGetProbeLast();
            AplicarEstado();
            if (Handy.Estado?.bSyncEnCurso == true || Handy.ProbeEstado?.bProbeEnCurso == true)
            {
                StartPollingEstado();
            }
        }
        finally
        {
            _cargandoEstado = false;
        }
    }

    /// <summary>Detiene el polling al destruir el componente.</summary>
    public void Dispose() => StopPollingEstado();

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
            // ValidadionServicio pone bResult=true también en Warning; solo limpiar en Success real.
            if (result.Severity == SeverityTag.Success)
            {
                // El secreto no debe quedar en memoria del formulario
                _apiKey = string.Empty;
                // Refresca estado sin snackbar vacío/ruido (PostGetEstado suele venir sin Message)
                await Handy.PostGetEstado();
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

            if (result.bResult && string.IsNullOrWhiteSpace(result.vchMessage) && Handy.UltimoResultado is { } r)
            {
                ShowSnake(new SeverityMessage(true, r.vchMessage, SeverityTag.Info));
            }

            await Handy.PostGetEstado();
            AplicarEstado();

            // La API encola y responde al instante; el worker sigue en background.
            if (result.bResult || Handy.Estado?.bSyncEnCurso == true)
            {
                StartPollingEstado();
            }
        }
        finally
        {
            _sincronizando = false;
            _fullBackfillEnCurso = false;
        }
    }

    /// <summary>Abre el diálogo con API key, backfill, sync inicial y probe.</summary>
    private async Task AbrirConfigAsync()
    {
        var parameters = new DialogParameters<HandySyncConfigDialog>
        {
            { x => x.Handy, Handy },
            { x => x.OnSyncEncolada, EventCallback.Factory.Create(this, OnConfigSyncEncoladaAsync) }
        };
        var options = new DialogOptions { CloseOnEscapeKey = true, MaxWidth = MaxWidth.Small, FullWidth = true };
        await DialogService.ShowAsync<HandySyncConfigDialog>("Configuración de sync", parameters, options);
        await Handy.PostGetEstado();
        await Handy.PostGetProbeLast();
        AplicarEstado();
        StateHasChanged();
    }

    private Task OnConfigSyncEncoladaAsync()
    {
        StartPollingEstado();
        return Task.CompletedTask;
    }

    private void StartPollingEstado()
    {
        if (_pollActivo)
        {
            return;
        }

        _pollActivo = true;
        _pollCts = new CancellationTokenSource();
        var ct = _pollCts.Token;
        _ = PollEstadoLoopAsync(ct);
    }

    private void StopPollingEstado()
    {
        _pollActivo = false;
        try
        {
            _pollCts?.Cancel();
        }
        catch
        {
            // ignore
        }

        _pollCts?.Dispose();
        _pollCts = null;
    }

    private async Task PollEstadoLoopAsync(CancellationToken ct)
    {
        var prevPedidos = Handy.Estado?.iPedidos ?? 0;
        try
        {
            // Hasta ~40 min de polling (backfill largo)
            for (var i = 0; i < 80 && !ct.IsCancellationRequested; i++)
            {
                await Task.Delay(TimeSpan.FromSeconds(30), ct);
                await Handy.PostGetEstado();
                await Handy.PostGetProbeLast();
                AplicarEstado();
                await InvokeAsync(StateHasChanged);

                var syncEnCurso = Handy.Estado?.bSyncEnCurso == true;
                var probeEnCurso = Handy.ProbeEstado?.bProbeEnCurso == true
                    || string.Equals(Handy.ProbeEstado?.vchEstado, "Running", StringComparison.OrdinalIgnoreCase);
                var pedidos = Handy.Estado?.iPedidos ?? 0;
                if (!syncEnCurso && !probeEnCurso)
                {
                    if (Handy.ProbeEstado is { iIdHandyProbeRun: > 0 } pe
                        && (string.Equals(pe.vchEstado, "Completed", StringComparison.OrdinalIgnoreCase)
                            || string.Equals(pe.vchEstado, "Done", StringComparison.OrdinalIgnoreCase)))
                    {
                        ShowSnake(new SeverityMessage(true,
                            $"Probe terminado. Con datos: {pe.iEndpointsConDatos}, OK: {pe.iEndpointsOk}, error: {pe.iEndpointsError}.",
                            SeverityTag.Success));
                    }

                    if (pedidos > prevPedidos)
                    {
                        ShowSnake(new SeverityMessage(true,
                            $"Sync terminada. Pedidos: {pedidos}.",
                            SeverityTag.Success));
                        await OnSincronizado.InvokeAsync();
                    }
                    else if (!probeEnCurso)
                    {
                        ShowSnake(new SeverityMessage(true,
                            $"Trabajo Handy terminado. Pedidos: {pedidos}, clientes: {Handy.Estado?.iClientes ?? 0}.",
                            SeverityTag.Info));
                        await OnSincronizado.InvokeAsync();
                    }

                    break;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // dispose / navegación
        }
        finally
        {
            _pollActivo = false;
        }
    }
}
