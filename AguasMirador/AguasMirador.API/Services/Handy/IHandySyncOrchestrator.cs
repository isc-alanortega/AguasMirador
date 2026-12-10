using EngramaCoreStandar.Results;

using AguasMirador.Share.DtoModels.HandySync;
using AguasMirador.Share.Objects.HandySync;

namespace AguasMirador.API.Services.Handy;

/// <summary>
/// Orquesta la sincronización Handy → TAMIA (HTTP a Handy + upserts vía <c>IHandySyncRepository</c>).
/// </summary>
public interface IHandySyncOrchestrator
{
	/// <summary>
	/// Ejecuta una sincronización inmediata.
	/// </summary>
	/// <param name="request">Empresa y modo (bFullBackfill = re-sync de maestros y ventas).</param>
	/// <param name="ct">Token de cancelación.</param>
	/// <returns>Resumen de recursos OK/error dentro de <see cref="Response{T}"/>.</returns>
	Task<Response<HandySyncResultado>> SyncAsync(DtoSyncHandyNow request, CancellationToken ct = default);
}
