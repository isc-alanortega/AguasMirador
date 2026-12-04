using AguasMirador.Share.DtoModels.HandySync;

namespace AguasMirador.API.Services.Handy;

/// <summary>
/// Job en background: cada 10 minutos sincroniza Handy si hay API key y HANDY_AUTO_SYNC=1.
/// </summary>
public sealed class HandySyncBackgroundService : BackgroundService
{
	private readonly IServiceScopeFactory _scopeFactory;
	private readonly ILogger<HandySyncBackgroundService> _logger;

	/// <summary>
	/// Inicializa el job con factory de scopes (scoped orchestrator/repo).
	/// </summary>
	public HandySyncBackgroundService(IServiceScopeFactory scopeFactory, ILogger<HandySyncBackgroundService> logger)
	{
		_scopeFactory = scopeFactory;
		_logger = logger;
	}

	/// <inheritdoc />
	protected override async Task ExecuteAsync(CancellationToken stoppingToken)
	{
		// Espera inicial para no competir con el arranque de Kestrel
		await Task.Delay(TimeSpan.FromSeconds(45), stoppingToken);

		while (!stoppingToken.IsCancellationRequested)
		{
			try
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
				var autoOn = autoCfg.bResult && (autoCfg.vchValor == "1" || string.Equals(autoCfg.vchValor, "true", StringComparison.OrdinalIgnoreCase));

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
			catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
			{
				break;
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error en HandySyncBackgroundService");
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
