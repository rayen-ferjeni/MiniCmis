using CmisWorkbench;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using CmisWorkbench.Services;
using Microsoft.Extensions.DependencyInjection;
internal class Program
{
    private static async Task Main(string[] args)
    {
        var builder = WebAssemblyHostBuilder.CreateDefault(args);
        builder.RootComponents.Add<App>("#app");
        builder.RootComponents.Add<HeadOutlet>("head::after");
        builder.Services.AddHttpClient<CmisCreateService>(client =>
        {
            client.BaseAddress = new Uri("https://localhost:7223/");
        });
        builder.Services.AddHttpClient<CmisExplorerService>(client =>
        {
            client.BaseAddress = new Uri("https://localhost:7223/");
        });
        builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
        builder.Services.AddHttpClient<CmisWorkbench.Services.CmisService>(client =>
        {
            client.BaseAddress = new Uri("https://localhost:7223/");
        });
        builder.Services.AddHttpClient<CmisTypesList>(client =>
        {
            client.BaseAddress = new Uri("https://localhost:7223/");
        });

        await builder.Build().RunAsync();
        
    }
}