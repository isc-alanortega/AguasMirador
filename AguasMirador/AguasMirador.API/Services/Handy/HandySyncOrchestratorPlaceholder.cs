using EngramaCoreStandar.Results;

using AguasMirador.Share.DtoModels.HandySync;
using AguasMirador.Share.Objects.HandySync;

namespace AguasMirador.API.Services.Handy;

/// <summary>
/// Placeholder temporal de <see cref="IHandySyncOrchestrator"/>; se reemplaza por la implementación real.
/// </summary>
public class HandySyncOrchestratorPlaceholder : IHandySyncOrchestrator
{
	/// <inheritdoc />
	public Task<Response<HandySyncResultado>> SyncAsync(DtoSyncHandyNow request, CancellationToken ct = default)
	{
		return Task.FromResult(Response<HandySyncResultado>.BadResult("Orchestrator pending", new HandySyncResultado
		{
			vchMessage = "Orchestrator pending",
			dtFinUtc = DateTime.UtcNow
		}));
	}
}
