using CmisWorkbench;
using CmisWorkbench.Services;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

internal class Program
{
    private static async Task Main(string[] args)
    {
        var builder = WebAssemblyHostBuilder.CreateDefault(args);
        builder.RootComponents.Add<App>("#app");
        builder.RootComponents.Add<HeadOutlet>("head::after");

       
        var apiBase = new Uri(builder.Configuration["ApiBaseUrl"] ?? "https://localhost:7223/");

        builder.Services.AddHttpClient<CmisCreateService>(client => client.BaseAddress = apiBase);
        builder.Services.AddHttpClient<CmisExplorerService>(client => client.BaseAddress = apiBase);
        builder.Services.AddHttpClient<CmisService>(client => client.BaseAddress = apiBase);
        builder.Services.AddHttpClient<CmisTypesList>(client => client.BaseAddress = apiBase);
        builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });

        await builder.Build().RunAsync();
    }
}