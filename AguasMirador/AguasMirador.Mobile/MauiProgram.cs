using AguasMirador.SharedUI;

using Microsoft.Extensions.Logging;

namespace AguasMirador.Mobile;

/// <summary>Host MAUI Blazor Hybrid (Android first) que monta SharedUI.</summary>
public static class MauiProgram
{
	/// <summary>Crea la app MAUI con SharedUI mock y HttpClient hacia la API (emulador → 10.0.2.2).</summary>
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
			});

		builder.Services.AddMauiBlazorWebView();
		builder.Services.AddAguasMiradorSharedUI();

#if ANDROID && DEBUG
		builder.Services.AddScoped(_ => new HttpClient
		{
			BaseAddress = new Uri("http://10.0.2.2:5320/")
		});
#else
		builder.Services.AddScoped(_ => new HttpClient
		{
			BaseAddress = new Uri("http://localhost:5320/")
		});
#endif

#if DEBUG
		builder.Services.AddBlazorWebViewDeveloperTools();
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
