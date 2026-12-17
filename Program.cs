using CardioLog;
using CardioLog.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient
{
    BaseAddress = new Uri(builder.HostEnvironment.BaseAddress)
});

builder.Services.AddSingleton<IAnalyticsService, AnalyticsService>();
builder.Services.AddSingleton<IExportService, ExportService>();
builder.Services.AddSingleton<IStorageService, IndexedDbStorageService>();
builder.Services.AddSingleton<IHealthBridgeService, HealthBridgeService>();
builder.Services.AddSingleton<IGitHubSyncService, GitHubSyncService>();
builder.Services.AddSingleton<ILocalizationService, LocalizationService>();

await builder.Build().RunAsync();
