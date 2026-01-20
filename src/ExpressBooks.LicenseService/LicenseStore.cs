using System;
using System.Collections.Concurrent;
using ExpressBooks.Licensing;

namespace ExpressBooks.LicenseService;

public class LicenseStore
{
    private readonly LicenseRepository _repository;

    private const int ClientDeviceLimit = 2;
    private const int AccountantDeviceLimit = 10;
    private const int GraceDays = 7;
    private const int DefaultSubscriptionDays = 365;
    private const int TrialDays = 14;
    private const int PayrollDurationDays = 180;

    public LicenseStore(LicenseRepository repository)
    {
        _repository = repository;
    }

    public ActivationResponse Activate(ActivationRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ProductKey) || request.ProductKey.Length < 8)
        {
            return FailureActivation(LicenseErrorCode.InvalidKey, "Invalid product key");
        }

        if (string.IsNullOrWhiteSpace(request.CustomerNumber))
        {
            return FailureActivation(LicenseErrorCode.InvalidInput, "Customer number required");
        }

        if (string.IsNullOrWhiteSpace(request.DeviceId))
        {
            return FailureActivation(LicenseErrorCode.InvalidInput, "DeviceId required");
        }

        var plan = ResolvePlan(request);
        if (request.CompanyCountRequested < 1 || request.CompanyCountRequested > plan.CompanyAllowance)
        {
            return FailureActivation(LicenseErrorCode.PlanLimitExceeded, "Company limit exceeded", plan.CompanyAllowance, request.CompanyCountRequested);
        }

        var payrollTier = ResolvePayrollTier(request);
        if (!payrollTier.IsValid)
        {
            return FailureActivation(LicenseErrorCode.PayrollTierInvalid, payrollTier.Message ?? "Invalid payroll tier");
        }

        var licenseId = Guid.NewGuid().ToString("N");
        var now = DateTimeOffset.UtcNow;
        var isTrial = request.RequestTrial;
        var expiry = isTrial ? now.AddDays(TrialDays) : now.AddDays(DefaultSubscriptionDays);
        var deviceLimit = plan.DeviceLimit;

        var payrollEnabled = plan.PayrollIncluded || (request.PayrollRequested && !isTrial && payrollTier.HasValue);
        if (!plan.PayrollIncluded && request.PayrollRequested)
        {
            if (string.IsNullOrWhiteSpace(request.PayrollKey))
            {
                return FailureActivation(LicenseErrorCode.InvalidKey, "Payroll key required");
            }

            if (!request.PayrollKey.StartsWith("PAY-", StringComparison.OrdinalIgnoreCase))
            {
                return FailureActivation(LicenseErrorCode.InvalidKey, "Invalid payroll key");
            }
        }

        var payrollExpiry = payrollEnabled ? expiry.AddDays(PayrollDurationDays) : (DateTimeOffset?)null;

        var subscriptionKey = GetSubscriptionKey(request.CustomerNumber, request.ProductKey);
        var roster = _repository.GetRoster(subscriptionKey);
        if (!roster.ContainsKey(request.DeviceId) && roster.Count >= deviceLimit)
        {
            return FailureActivation(LicenseErrorCode.DeviceLimitReached, "Device limit reached", deviceLimit, roster.Count);
        }

        roster.TryAdd(request.DeviceId, true);
        var response = new ActivationResponse(
            Success: true,
            LicenseId: licenseId,
            ExpiryUtc: expiry,
            PayrollEnabled: payrollEnabled,
            PayrollExpiryUtc: payrollExpiry,
            State: LicenseState.Active,
            GraceDays: GraceDays,
            DevicesAllowed: deviceLimit,
            DevicesInUse: roster.Count,
            TrialDaysRemaining: isTrial ? TrialDays : 0,
            ErrorCode: LicenseErrorCode.None,
            Message: "Activated",
            PlanName: plan.PlanName,
            CompanyAllowance: plan.CompanyAllowance,
            CompanyCountGranted: request.CompanyCountRequested,
            UsersAllowed: plan.UsersAllowed,
            PayrollIncluded: plan.PayrollIncluded,
            PayrollTier: payrollTier.TierName,
            PayrollEmployeeCap: payrollTier.EmployeeCap);

        var stored = new StoredLicenseRecord(
            request.CustomerNumber,
            request.ProductKey,
            request.DeviceId,
            response,
            payrollExpiry,
            isTrial,
            plan.PlanName,
            plan.CompanyAllowance,
            request.CompanyCountRequested,
            plan.UsersAllowed,
            plan.DeviceLimit,
            plan.PayrollIncluded,
            payrollTier.TierName,
            payrollTier.EmployeeCap);

        _repository.SaveLicense(licenseId, stored);
        _repository.SaveRoster(subscriptionKey, roster);
        return response;
    }

    public HeartbeatResponse Heartbeat(HeartbeatRequest request)
    {
        if (!_repository.TryGetLicense(request.LicenseId, out var license))
        {
            return new HeartbeatResponse(false, request.LicenseId, DateTimeOffset.MinValue, false, null, 0, LicenseState.Revoked, LicenseErrorCode.UnknownLicense, "License not found", string.Empty, 0, 0, 0, 0, 0, false, null, null);
        }

        var now = DateTimeOffset.UtcNow;
        var state = license.Response.State;
        if (license.Response.ExpiryUtc < now || license.Response.ExpiryUtc.AddDays(GraceDays) < now)
        {
            state = LicenseState.Expired;
        }
        else if (license.Response.ExpiryUtc < now.AddDays(GraceDays))
        {
            state = LicenseState.Grace;
        }

        var payrollEnabled = license.Response.PayrollEnabled;
        var payrollExpiry = license.PayrollExpiryUtc;
        if (payrollExpiry.HasValue && payrollExpiry.Value < now)
        {
            payrollEnabled = false;
        }

        var trialDaysRemaining = license.IsTrial ? Math.Max(0, (int)(license.Response.ExpiryUtc - now).TotalDays) : 0;

        var subscriptionKey = GetSubscriptionKey(license.CustomerNumber, license.ProductKey);
        var roster = _repository.GetRoster(subscriptionKey);
        var devicesInUse = roster.Count;
        var devicesAllowed = license.DeviceLimit;

        return new HeartbeatResponse(
            true,
            request.LicenseId,
            license.Response.ExpiryUtc,
            payrollEnabled,
            payrollExpiry,
            trialDaysRemaining,
            state,
            LicenseErrorCode.None,
            null,
            license.PlanName,
            license.CompanyAllowance,
            license.CompanyCountGranted,
            license.UsersAllowed,
            devicesAllowed,
            devicesInUse,
            license.PayrollIncluded,
            license.PayrollTier,
            license.PayrollEmployeeCap);
    }

    public RevokeResponse Revoke(RevokeRequest request)
    {
        if (!_repository.TryGetLicense(request.LicenseId, out var license))
        {
            return new RevokeResponse(false, LicenseState.Revoked, "License not found");
        }

        var updated = license with { Response = license.Response with { State = LicenseState.Revoked } };
        _repository.SaveLicense(request.LicenseId, updated);
        return new RevokeResponse(true, LicenseState.Revoked, null);
    }

    public TransferTokenResponse CreateTransferToken(TransferTokenRequest request)
    {
        if (!_repository.TryGetLicense(request.LicenseId, out _))
        {
            return new TransferTokenResponse(false, string.Empty, DateTimeOffset.MinValue, "License not found");
        }

        var token = Convert.ToBase64String(Guid.NewGuid().ToByteArray());
        var expires = DateTimeOffset.UtcNow.AddHours(4);
        return new TransferTokenResponse(true, token, expires, null);
    }

    private static PlanInfo ResolvePlan(ActivationRequest request)
    {
        var productKey = request.ProductKey ?? string.Empty;
        var planCode = request.PlanCode ?? string.Empty;

        if (productKey.StartsWith("FIRM-", StringComparison.OrdinalIgnoreCase) || planCode.Equals("FIRM", StringComparison.OrdinalIgnoreCase) || ContainsAccountant(request.Edition))
        {
            return new PlanInfo("Accountant Firm", 50, 10, AccountantDeviceLimit, PayrollIncluded: true);
        }

        if (productKey.StartsWith("SMB1-", StringComparison.OrdinalIgnoreCase) || planCode.Equals("SMB1", StringComparison.OrdinalIgnoreCase))
        {
            return new PlanInfo("SMB-1", 1, 3, ClientDeviceLimit, PayrollIncluded: false);
        }

        if (productKey.StartsWith("SMB2-", StringComparison.OrdinalIgnoreCase) || planCode.Equals("SMB2", StringComparison.OrdinalIgnoreCase))
        {
            return new PlanInfo("SMB-2", 2, 4, ClientDeviceLimit, PayrollIncluded: false);
        }

        if (productKey.StartsWith("SMB5-", StringComparison.OrdinalIgnoreCase) || planCode.Equals("SMB5", StringComparison.OrdinalIgnoreCase))
        {
            return new PlanInfo("SMB-5", 5, 5, ClientDeviceLimit, PayrollIncluded: false);
        }

        // Fallback: treat accountant edition as firm; otherwise single-company SMB
        if (ContainsAccountant(request.Edition))
        {
            return new PlanInfo("Accountant Firm", 50, 10, AccountantDeviceLimit, PayrollIncluded: true);
        }

        return new PlanInfo("SMB-1", 1, 3, ClientDeviceLimit, PayrollIncluded: false);
    }

    private static bool ContainsAccountant(string edition)
    {
        return !string.IsNullOrWhiteSpace(edition) && edition.Contains("accountant", StringComparison.OrdinalIgnoreCase);
    }

    private static PayrollTierResult ResolvePayrollTier(ActivationRequest request)
    {
        if (!request.PayrollRequested)
        {
            return PayrollTierResult.None();
        }

        var tier = request.PayrollTier ?? string.Empty;
        if (tier.Equals("Payroll-10", StringComparison.OrdinalIgnoreCase))
        {
            return PayrollTierResult.Valid("Payroll-10", 10);
        }

        if (tier.Equals("Payroll-30", StringComparison.OrdinalIgnoreCase))
        {
            return PayrollTierResult.Valid("Payroll-30", 30);
        }

        if (tier.Equals("Payroll-Unlimited", StringComparison.OrdinalIgnoreCase))
        {
            return PayrollTierResult.Valid("Payroll-Unlimited", null);
        }

        return PayrollTierResult.Invalid("Unsupported payroll tier");
    }

    private static string GetSubscriptionKey(string customerNumber, string productKey) => $"{customerNumber}:{productKey}";

    private static ActivationResponse FailureActivation(LicenseErrorCode code, string message, int allowed = 0, int used = 0)
    {
        return new ActivationResponse(false, string.Empty, DateTimeOffset.MinValue, false, null, LicenseState.Revoked, GraceDays, allowed, used, 0, code, message, string.Empty, 0, 0, 0, false, null, null);
    }

    private record PlanInfo(string PlanName, int CompanyAllowance, int UsersAllowed, int DeviceLimit, bool PayrollIncluded);

    private record PayrollTierResult(bool IsValid, string? TierName, int? EmployeeCap, string? Message)
    {
        public static PayrollTierResult Valid(string tier, int? cap) => new(true, tier, cap, null);
        public static PayrollTierResult Invalid(string message) => new(false, null, null, message);
        public static PayrollTierResult None() => new(true, null, null, null);

        public bool HasValue => TierName != null;
    }
}
