using System;
using System.Net.Http;
using ExpressBooks.Licensing;
using ExpressBooks.Transfer;

namespace ExpressBooks.Shared.UI;

/// <summary>
/// Minimal service factory to reuse HTTP clients and shared services across WPF shells.
/// </summary>
public static class AppServices
{
    public static LicensingClient CreateLicensingClient(string? baseUrl)
    {
        var resolved = ResolveBaseUri(baseUrl);
        var httpClient = new HttpClient { BaseAddress = resolved };
        return new LicensingClient(httpClient);
    }

    public static TransferPackageService CreateTransferService() => new();

    private static Uri ResolveBaseUri(string? baseUrl)
    {
        var candidate = string.IsNullOrWhiteSpace(baseUrl)
            ? Environment.GetEnvironmentVariable("EXPRESSBOOKS_LICENSE_URL") ?? "http://localhost:5107"
            : baseUrl.Trim();

        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri))
        {
            throw new InvalidOperationException("Invalid license service URL.");
        }

        return uri;
    }
}
