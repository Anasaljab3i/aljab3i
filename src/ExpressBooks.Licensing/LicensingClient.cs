using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ExpressBooks.Licensing;

/// <summary>
/// Lightweight client for the license service with simple entitlement caching.
/// </summary>
public class LicensingClient
{
    private readonly HttpClient _httpClient;
    private EntitlementCache? _cache;

    public LicensingClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public EntitlementCache? CachedEntitlement => _cache;

    public async Task<ActivationResponse?> ActivateAsync(ActivationRequest request, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.PostAsJsonAsync("/activate", request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var payload = await response.Content.ReadFromJsonAsync<ActivationResponse>(cancellationToken: cancellationToken);
        CacheFromActivation(payload);
        return payload;
    }

    public async Task<HeartbeatResponse?> HeartbeatAsync(HeartbeatRequest request, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.PostAsJsonAsync("/heartbeat", request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var payload = await response.Content.ReadFromJsonAsync<HeartbeatResponse>(cancellationToken: cancellationToken);
        CacheFromHeartbeat(payload);
        return payload;
    }

    public async Task<RevokeResponse?> RevokeAsync(RevokeRequest request, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.PostAsJsonAsync("/revoke", request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<RevokeResponse>(cancellationToken: cancellationToken);
    }

    public async Task<TransferTokenResponse?> RequestTransferTokenAsync(TransferTokenRequest request, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.PostAsJsonAsync("/transfer-token", request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<TransferTokenResponse>(cancellationToken: cancellationToken);
    }

    public async Task<bool> PingAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var response = await _httpClient.GetAsync("/healthz", cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch
        {
            return false;
        }
    }

    private void CacheFromActivation(ActivationResponse? payload)
    {
        if (payload is null || !payload.Success)
        {
            return;
        }

        _cache = new EntitlementCache(payload.LicenseId, payload.ExpiryUtc, payload.PayrollEnabled, payload.State, DateTimeOffset.UtcNow);
    }

    private void CacheFromHeartbeat(HeartbeatResponse? payload)
    {
        if (payload is null || !payload.Success)
        {
            return;
        }

        _cache = new EntitlementCache(payload.LicenseId, payload.ExpiryUtc, payload.PayrollEnabled, payload.State, DateTimeOffset.UtcNow);
    }
}
