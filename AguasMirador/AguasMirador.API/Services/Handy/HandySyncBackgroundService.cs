using AguasMirador.Share.DtoModels.HandySync;

namespace AguasMirador.API.Services.Handy;

/// <summary>
/// Job en background: procesa la cola de sync manual y, cada 10 minutos, auto-sync si está habilitado.
/// </summary>
public sealed class HandySyncBackgroundService : BackgroundService
{
	private readonly IServiceScopeFactory _scopeFactory;
	private readonly HandySyncWorkQueue _queue;
	private readonly ILogger<HandySyncBackgroundService> _logger;

	/// <summary>
	/// Inicializa el job con factory de scopes, cola manual y logger.
	/// </summary>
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
		// Espera inicial para no competir con el arranque de Kestrel
		await Task.Delay(TimeSpan.FromSeconds(45), stoppingToken);

		var queueTask = ProcessQueueAsync(stoppingToken);
		var autoTask = ProcessAutoSyncAsync(stoppingToken);
		await Task.WhenAll(queueTask, autoTask);
	}

	/// <summary>Consume la cola de sync manual (backfill / sync ahora) sin cancelar por el HTTP del cliente.</summary>
	private async Task ProcessQueueAsync(CancellationToken stoppingToken)
	{
		while (!stoppingToken.IsCancellationRequested)
		{
			DtoSyncHandyNow? request = null;
			try
			{
				request = await _queue.DequeueAsync(stoppingToken);
				_logger.LogInformation(
					"Handy sync encolada iniciando (fullBackfill={Full})…",
					request.bFullBackfill);

				using var scope = _scopeFactory.CreateScope();
				var orchestrator = scope.ServiceProvider.GetRequiredService<IHandySyncOrchestrator>();
				// Solo se cancela al apagar la API — no al cerrar el browser.
				var result = await orchestrator.SyncAsync(request, stoppingToken);

				if (result.IsSuccess)
				{
					_logger.LogInformation("Handy sync encolada OK: {Msg}", result.Data?.vchMessage ?? result.Message);
				}
				else
				{
					_logger.LogWarning("Handy sync encolada: {Msg}", result.Message);
				}
			}
			catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
			{
				break;
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error ejecutando sync Handy encolada");
			}
			finally
			{
				if (request is not null)
				{
					_queue.MarkCompleted();
				}
			}
		}
	}

	/// <summary>Auto-sync incremental cada 10 min si hay token y HANDY_AUTO_SYNC=1.</summary>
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
						_logger.LogInformation("Handy auto-sync iniciando (cada 10 min)…");
						var result = await orchestrator.SyncAsync(new DtoSyncHandyNow
						{
							iIdEmpresa = 1,
							bFullBackfill = false
						}, stoppingToken);

						if (result.IsSuccess)
						{
							_logger.LogInformation("Handy auto-sync OK: {Msg}", result.Data?.vchMessage);
						}
						else
						{
							_logger.LogWarning("Handy auto-sync: {Msg}", result.Message);
						}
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
