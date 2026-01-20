using System;
using ExpressBooks.Licensing;
using ExpressBooks.Transfer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ExpressBooks.Infrastructure;

namespace ExpressBooks.Shared.UI;

/// <summary>
/// Shared host builder for WPF shells: wires DI + HttpClientFactory and shared services.
/// </summary>
public static class AppHost
{
    public static IHost Build(Action<IServiceCollection>? configure = null)
    {
        return Host.CreateDefaultBuilder()
            .ConfigureServices(services =>
            {
                services.AddHttpClient("license");
                services.AddSingleton<LicensingClientFactory>();
                services.AddSingleton<TransferPackageService>();
                DatabaseRegistration.AddExpressBooksDbContext(services);
                configure?.Invoke(services);
            })
            .Build();
    }
}
