using System.Collections.Concurrent;

using AguasMirador.SharedUI.Abstractions;

namespace AguasMirador.SharedUI.Platform;

/// <summary>Secure storage en memoria (solo desarrollo / mock).</summary>
public sealed class MockSecureStorageHostService : ISecureStorageHostService
{
	private readonly ConcurrentDictionary<string, string> _store = new(StringComparer.OrdinalIgnoreCase);

	/// <inheritdoc />
	public Task SetAsync(string key, string value)
	{
		_store[key] = value;
		return Task.CompletedTask;
	}

	/// <inheritdoc />
	public Task<string?> GetAsync(string key) =>
		Task.FromResult(_store.TryGetValue(key, out var v) ? v : null);

	/// <inheritdoc />
	public Task RemoveAsync(string key)
	{
		_store.TryRemove(key, out _);
		return Task.CompletedTask;
	}
}
