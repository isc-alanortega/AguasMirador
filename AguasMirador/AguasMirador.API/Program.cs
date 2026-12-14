using EngramaCoreStandar.Extensions;

using System.Reflection;

using AguasMirador.API.EngramaLevels.Domain.Core;
using AguasMirador.API.EngramaLevels.Domain.Interfaces;
using AguasMirador.API.EngramaLevels.Infrastructure.Interfaces;
using AguasMirador.API.EngramaLevels.Infrastructure.Repository;
using AguasMirador.API.Services.Handy;
using AguasMirador.API.Services.Reportes;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();


builder.Services.AddScoped<ITestDomain, TestDomain>();
builder.Services.AddScoped<ITestRepository, TestRepository>();

builder.Services.AddScoped<IDashboardInteligenciaDomain, DashboardInteligenciaDomain>();
builder.Services.AddScoped<IDashboardInteligenciaRepository, DashboardInteligenciaRepository>();

builder.Services.AddScoped<IDistribuidoresRutasDomain, DistribuidoresRutasDomain>();
builder.Services.AddScoped<IDistribuidoresRutasRepository, DistribuidoresRutasRepository>();

builder.Services.AddScoped<IClientesDomain, ClientesDomain>();
builder.Services.AddScoped<IClientesRepository, ClientesRepository>();

builder.Services.AddScoped<IReporteEmailService, SmtpReporteEmailService>();
builder.Services.AddScoped<IReportesDomain, ReportesDomain>();

// Sincronización Handy: config, upserts SP, cliente HTTP, orquestador y job 10 min
builder.Services.AddScoped<IHandySyncDomain, HandySyncDomain>();
builder.Services.AddScoped<IHandySyncRepository, HandySyncRepository>();
builder.Services.AddSingleton<HandySyncLock>();
builder.Services.AddSingleton<HandySyncWorkQueue>();
builder.Services.AddHttpClient(HandyApiClient.HttpClientName, client =>
{
	// Backfill de ~11k pedidos + páginas Handy puede superar 5 min.
	client.Timeout = TimeSpan.FromMinutes(30);
});
builder.Services.AddScoped<HandyApiClient>();
builder.Services.AddScoped<HandyProbeService>();
builder.Services.AddScoped<IHandySyncOrchestrator, HandySyncOrchestrator>();
builder.Services.AddHostedService<HandySyncBackgroundService>();

// Ensure the AddEngramaDependenciesAPI method is defined in the above namespace
builder.Services.AddEngramaDependenciesAPI();



/*Swagger configuration*/
builder.Services.AddSwaggerGen(options =>
{
	// using System.Reflection;
	var xmlFilename = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
	var path = Path.Combine(AppContext.BaseDirectory, xmlFilename);
	options.IncludeXmlComments(path);

});




var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
	app.UseSwagger();
	app.UseSwaggerUI();
}

app.UseCors(x => x
					.AllowAnyMethod()
					.AllowAnyHeader()
					.SetIsOriginAllowed(origin => true) // allow any origin
					.AllowCredentials());


app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
