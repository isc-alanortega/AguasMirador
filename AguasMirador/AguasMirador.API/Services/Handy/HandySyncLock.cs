namespace AguasMirador.API.Services.Handy;

/// <summary>
/// Candado global para que el botón manual y el job de 10 min no sincronicen a la vez.
/// </summary>
public sealed class HandySyncLock
{
	private readonly SemaphoreSlim _gate = new(1, 1);

	/// <summary>Intenta entrar sin esperar; false si ya hay sync en curso.</summary>
	public bool TryEnter() => _gate.Wait(0);

	/// <summary>Libera el candado.</summary>
	public void Exit() => _gate.Release();
}
