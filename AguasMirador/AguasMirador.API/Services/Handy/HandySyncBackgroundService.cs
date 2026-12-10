using AguasMirador.Share.DtoModels.HandySync;

namespace AguasMirador.API.Services.Handy;

/// <summary>
/// Job en background: cola de sync/probe manual y auto-sync cada 10 minutos.
/// </summary>
public sealed class HandySyncBackgroundService : BackgroundService
{
	private readonly IServiceScopeFactory _scopeFactory;
	private readonly HandySyncWorkQueue _queue;
	private readonly ILogger<HandySyncBackgroundService> _logger;

	/// <summary>Inicializa el job.</summary>
	public HandySyncBackgroundService(
		IServiceScopeFactory scopeFactory,
		HandySyncWorkQueue queue,
		ILogger<HandySyncBackgroundService> logger)
	{
		_scopeFactory = scopeFactory;
		_queue = queue;
		_logger = logger;
	}

	/// <inheritdoc />
	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		await Task.Delay(TimeSpan.FromSeconds(45), stoppingToken);
		var queueTask = ProcessQueueAsync(stoppingToken);
		var autoTask = ProcessAutoSyncAsync(stoppingToken);
		await Task.WhenAll(queueTask, autoTask);
	}

	private async Task ProcessQueueAsync(CancellationToken stoppingToken)
	{
		while (!stoppingToken.IsCancellationRequested)
		{
			HandyWorkItem? item = null;
			try
			{
				item = await _queue.DequeueAsync(stoppingToken);
				using var scope = _scopeFactory.CreateScope();

				if (item.Kind == HandyWorkKind.Probe)
				{
					_logger.LogInformation("Handy probe exhaustivo iniciando…");
					var probe = scope.ServiceProvider.GetRequiredService<HandyProbeService>();
					var result = await probe.RunAllAsync(item.Probe?.iIdEmpresa ?? 1, stoppingToken);
					if (result.IsSuccess)
					{
						_logger.LogInformation("Handy probe OK: {Msg}", result.Message);
					}
					else
					{
						_logger.LogWarning("Handy probe: {Msg}", result.Message);
					}
				}
				else
				{
					var request = item.Sync ?? new DtoSyncHandyNow();
					_logger.LogInformation("Handy sync encolada (fullBackfill={Full})…", request.bFullBackfill);
					var orchestrator = scope.ServiceProvider.GetRequiredService<IHandySyncOrchestrator>();
					var result = await orchestrator.SyncAsync(request, stoppingToken);
					if (result.IsSuccess)
					{
						_logger.LogInformation("Handy sync OK: {Msg}", result.Data?.vchMessage ?? result.Message);
					}
					else
					{
						_logger.LogWarning("Handy sync: {Msg}", result.Message);
					}
				}
			}
			catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
			{
				break;
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error en cola Handy (sync/probe)");
			}
			finally
			{
				if (item is not null)
				{
					_queue.MarkCompleted();
				}
			}
		}
	}

	private async Task ProcessAutoSyncAsync(CancellationToken stoppingToken)
	{
		while (!stoppingToken.IsCancellationRequested)
		{
			try
			{
				if (!_queue.IsBusy)
				{
					using var scope = _scopeFactory.CreateScope();
					var repo = scope.ServiceProvider.GetRequiredService<EngramaLevels.Infrastructure.Interfaces.IHandySyncRepository>();
					var orchestrator = scope.ServiceProvider.GetRequiredService<IHandySyncOrchestrator>();

					var tokenCfg = await repo.spGetCfgParametro(new EngramaLevels.Infrastructure.Entity.spGetCfgParametro.Request
					{
						iIdEmpresa = 1,
						vchClave = "HANDY_BEARER_TOKEN"
					});
					var autoCfg = await repo.spGetCfgParametro(new EngramaLevels.Infrastructure.Entity.spGetCfgParametro.Request
					{
						iIdEmpresa = 1,
						vchClave = "HANDY_AUTO_SYNC"
					});

					var hasToken = tokenCfg.bResult && !string.IsNullOrWhiteSpace(tokenCfg.vchValor);
					var autoOn = autoCfg.bResult && (autoCfg.vchValor == "1"
						|| string.Equals(autoCfg.vchValor, "true", StringComparison.OrdinalIgnoreCase));

					if (hasToken && autoOn)
					{
						_logger.LogInformation("Handy auto-sync iniciando…");
						await orchestrator.SyncAsync(new DtoSyncHandyNow { iIdEmpresa = 1, bFullBackfill = false }, stoppingToken);
					}
				}
			}
			catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
			{
				break;
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error en HandySyncBackgroundService (auto)");
			}

			try
			{
				await Task.Delay(TimeSpan.FromMinutes(10), stoppingToken);
			}
			catch (OperationCanceledException)
			{
				break;
			}
		}
	}
}
