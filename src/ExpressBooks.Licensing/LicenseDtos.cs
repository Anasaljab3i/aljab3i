using System;

namespace ExpressBooks.Licensing;

public record ActivationRequest(
    string ProductKey,
    string CustomerNumber,
    string DeviceId,
    string Edition,
    string? PlanCode = null,
    int CompanyCountRequested = 1,
    bool RequestTrial = false,
    bool PayrollRequested = false,
    string? PayrollKey = null,
    string? PayrollTier = null);

public record ActivationResponse(
    bool Success,
    string LicenseId,
    DateTimeOffset ExpiryUtc,
    bool PayrollEnabled,
    DateTimeOffset? PayrollExpiryUtc,
    LicenseState State,
    int GraceDays,
    int DevicesAllowed,
    int DevicesInUse,
    int TrialDaysRemaining,
    LicenseErrorCode ErrorCode,
    string? Message,
    string PlanName,
    int CompanyAllowance,
    int CompanyCountGranted,
    int UsersAllowed,
    bool PayrollIncluded,
    string? PayrollTier,
    int? PayrollEmployeeCap);

public record HeartbeatRequest(string LicenseId, string DeviceId);

public record HeartbeatResponse(
    bool Success,
    string LicenseId,
    DateTimeOffset ExpiryUtc,
    bool PayrollEnabled,
    DateTimeOffset? PayrollExpiryUtc,
    int TrialDaysRemaining,
    LicenseState State,
    LicenseErrorCode ErrorCode,
    string? Message,
    string PlanName,
    int CompanyAllowance,
    int CompanyCountGranted,
    int UsersAllowed,
    int DevicesAllowed,
    int DevicesInUse,
    bool PayrollIncluded,
    string? PayrollTier,
    int? PayrollEmployeeCap);

public record RevokeRequest(string LicenseId, string Reason);

public record RevokeResponse(bool Success, LicenseState State, string? Message);

public record TransferTokenRequest(string LicenseId, string Recipient);

public record TransferTokenResponse(bool Success, string Token, DateTimeOffset ExpiresUtc, string? Message);

public record EntitlementCache(
    string LicenseId,
    DateTimeOffset ExpiryUtc,
    bool PayrollEnabled,
    LicenseState State,
    DateTimeOffset LastValidatedUtc);
