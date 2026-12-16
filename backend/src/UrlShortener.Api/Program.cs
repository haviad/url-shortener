using UrlShortener.Api.Data;
using UrlShortener.Api.Dtos;
using UrlShortener.Api.Endpoints;
using UrlShortener.Api.Hubs;
using UrlShortener.Api.Services;
using UrlShortener.Api.Simulator;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

builder.Services.AddDbContext<AppDbContext>(o => o.UseNpgsql(config.GetConnectionString("Default")));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<LinkService>();
builder.Services.AddSingleton<ILinkNotifier, SignalRLinkNotifier>();
builder.Services.AddSignalR();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();

var simulatorOn = config.GetValue<bool>("Simulator:Enabled");
if (simulatorOn)
{
    builder.Services.AddHostedService<ClickSimulator>();
}

var app = builder.Build();

app.UseExceptionHandler();

if (config.GetValue<bool>("Database:MigrateOnStart"))
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

app.MapLinkEndpoints();
app.MapHub<LinkHub>("/hubs/links");
app.MapGet("/api/info", () => new InfoDto(simulatorOn));
app.MapGet("/healthz", () => "ok");

app.Run();

// Lets the test project start the app with WebApplicationFactory.
public partial class Program;
