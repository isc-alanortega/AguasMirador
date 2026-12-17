using AguasMirador.Client;
using AguasMirador.SharedUI;

using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<AguasMirador.Client.App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// API real (aún no usada en mock): mismo puerto que AguasMirador.API.
builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri("http://localhost:5320/") });
builder.Services.AddAguasMiradorSharedUI();

await builder.Build().RunAsync();
