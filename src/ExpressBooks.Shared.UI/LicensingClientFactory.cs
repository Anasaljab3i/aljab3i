using System;
using System.Net.Http;
using ExpressBooks.Licensing;

namespace ExpressBooks.Shared.UI;

/// <summary>
/// Creates LicensingClient instances using the shared IHttpClientFactory.
/// Base addresses are resolved per call to match user-specified endpoints.
/// </summary>
public class LicensingClientFactory
{
    private readonly IHttpClientFactory _httpClientFactory;

    public LicensingClientFactory(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public LicensingClient Create(string? baseUrl)
    {
        var resolved = ResolveBaseUri(baseUrl);
        var httpClient = _httpClientFactory.CreateClient("license");
        httpClient.BaseAddress = resolved;
        return new LicensingClient(httpClient);
    }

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
