using AlpacaDashboard.Components;
using AlpacaDashboard.Services;

// ------------------------------------------------------------
// AlpacaDashboard - a local Blazor web dashboard for Alpaca.
// PAPER TRADING ONLY: always uses Environments.Paper (fake money).
// Run with `dotnet run` and open http://localhost:5080
// ------------------------------------------------------------

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddSingleton<AlpacaService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error", createScopeForErrors: true);
}

app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();
