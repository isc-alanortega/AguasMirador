using AguasMirador.SharedUI.Abstractions;
using AguasMirador.SharedUI.Platform;
using AguasMirador.SharedUI.Services;

using Microsoft.Extensions.DependencyInjection;

using MudBlazor.Services;

namespace AguasMirador.SharedUI;

/// <summary>
/// Registro único de servicios SharedUI (MudBlazor + mock móvil + stubs de plataforma).
/// Los hosts pueden reemplazar I*HostService con implementaciones nativas más adelante.
/// </summary>
public static class SharedUiServiceExtensions
{
	/// <summary>
	/// Agrega MudBlazor, estado de sesión, mock operativo y stubs de GPS/cámara/red/storage.
	/// </summary>
	public static IServiceCollection AddAguasMiradorSharedUI(this IServiceCollection services)
	{
		services.AddMudServices();
		services.AddSingleton<MiradorMovilMockService>();
		// Singleton: en WASM/MAUI WebView el Scoped se comporta como app-lifetime; el evento de sesión debe llegar al layout.
		services.AddSingleton<MovilSessionState>();
		services.AddSingleton<IGpsHostService, MockGpsHostService>();
		services.AddSingleton<IConnectivityHostService, MockConnectivityHostService>();
		services.AddSingleton<IEvidenceCameraService, MockEvidenceCameraService>();
		services.AddSingleton<ISecureStorageHostService, MockSecureStorageHostService>();
		return services;
	}
}
