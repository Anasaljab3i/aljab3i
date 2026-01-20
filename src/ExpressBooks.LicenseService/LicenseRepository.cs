using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using ExpressBooks.Licensing;

namespace ExpressBooks.LicenseService;

public class LicenseRepository
{
    private readonly string _filePath;
    private readonly object _sync = new();
    private RepositoryState _state;

    public LicenseRepository(string? storagePath = null)
    {
        _filePath = string.IsNullOrWhiteSpace(storagePath)
            ? Path.Combine(AppContext.BaseDirectory, "licenses.json")
            : storagePath;
        _state = Load();
    }

    public bool TryGetLicense(string licenseId, out StoredLicenseRecord record)
    {
        lock (_sync)
        {
            return _state.Licenses.TryGetValue(licenseId, out record!);
        }
    }

    public void SaveLicense(string licenseId, StoredLicenseRecord record)
    {
        lock (_sync)
        {
            _state.Licenses[licenseId] = record;
            Persist();
        }
    }

    public ConcurrentDictionary<string, bool> GetRoster(string subscriptionKey)
    {
        lock (_sync)
        {
            if (_state.Rosters.TryGetValue(subscriptionKey, out var roster))
            {
                return new ConcurrentDictionary<string, bool>(roster);
            }

            return new ConcurrentDictionary<string, bool>();
        }
    }

    public void SaveRoster(string subscriptionKey, ConcurrentDictionary<string, bool> roster)
    {
        lock (_sync)
        {
            _state.Rosters[subscriptionKey] = new Dictionary<string, bool>(roster);
            Persist();
        }
    }

    private RepositoryState Load()
    {
        try
        {
            if (File.Exists(_filePath))
            {
                var json = File.ReadAllText(_filePath);
                var state = JsonSerializer.Deserialize<RepositoryState>(json);
                if (state != null)
                {
                    return state;
                }
            }
        }
        catch
        {
            // Ignore and fall back to empty
        }

        return new RepositoryState();
    }

    private void Persist()
    {
        var json = JsonSerializer.Serialize(_state, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_filePath, json);
    }
}

public record StoredLicenseRecord(
    string CustomerNumber,
    string ProductKey,
    string DeviceId,
    ActivationResponse Response,
    DateTimeOffset? PayrollExpiryUtc,
    bool IsTrial,
    string PlanName,
    int CompanyAllowance,
    int CompanyCountGranted,
    int UsersAllowed,
    int DeviceLimit,
    bool PayrollIncluded,
    string? PayrollTier,
    int? PayrollEmployeeCap);

public class RepositoryState
{
    public Dictionary<string, StoredLicenseRecord> Licenses { get; set; } = new();
    public Dictionary<string, Dictionary<string, bool>> Rosters { get; set; } = new();
}
