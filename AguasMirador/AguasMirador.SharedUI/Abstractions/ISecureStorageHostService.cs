namespace AguasMirador.SharedUI.Abstractions;

/// <summary>Almacenamiento seguro de sesión / PIN (mock en memoria).</summary>
public interface ISecureStorageHostService
{
	Task SetAsync(string key, string value);

	Task<string?> GetAsync(string key);

	Task RemoveAsync(string key);
}
