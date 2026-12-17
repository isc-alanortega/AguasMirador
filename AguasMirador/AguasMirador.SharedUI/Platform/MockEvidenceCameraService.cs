using AguasMirador.SharedUI.Abstractions;

namespace AguasMirador.SharedUI.Platform;

/// <summary>Cámara mock: genera nombre de archivo sin abrir hardware.</summary>
public sealed class MockEvidenceCameraService : IEvidenceCameraService
{
	/// <inheritdoc />
	public Task<string> CapturarEvidenciaAsync(string contexto)
	{
		var nombre = $"{contexto}_{DateTime.Now:yyyyMMdd_HHmmss}.jpg";
		return Task.FromResult(nombre);
	}
}
