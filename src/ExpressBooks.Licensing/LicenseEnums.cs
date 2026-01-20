using System;

namespace ExpressBooks.Licensing;

public enum LicenseState
{
    Trial,
    Active,
    Grace,
    Expired,
    Revoked
}

public enum LicenseErrorCode
{
    None,
    InvalidInput,
    InvalidKey,
    DeviceLimitReached,
    UnknownLicense,
    Expired,
    Revoked,
    ServerError,
    PlanLimitExceeded,
    PayrollTierInvalid
}
