using EngramaCoreStandar.Extensions;

using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

using MudBlazor.Services;

using AguasMirador.PWA;
using AguasMirador.PWA.Helpers;
using AguasMirador.PWA.Modules.DashboardInteligencia.Services;
using AguasMirador.PWA.Modules.OperacionMocks.Services;
using AguasMirador.PWA.Shared.Workspace;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");


// Misma URL que AguasMirador.API launchSettings (http://localhost:5320).
var url = "http://localhost:5320/";

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(url) });



builder.Services.AddMudServices();

/*Engrama -> Services to call the API using the engrama Tools*/
builder.Services.AddScoped<LoadingState>();

builder.Services.AddEngramaDependenciesBlazor();

/*Workspace Service for tab management*/
builder.Services.AddSingleton<WorkspaceService>();

/*Dashboard ejecutivo — servicio mock (Fase 1 UI sin API real)*/
builder.Services.AddScoped<MockDashboardService>();
builder.Services.AddSingleton<MiradorOperacionMockService>();

await builder.Build().RunAsync();
