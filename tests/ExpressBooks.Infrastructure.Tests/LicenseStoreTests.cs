using System;
using System.IO;
using ExpressBooks.LicenseService;
using ExpressBooks.Licensing;
using Xunit;

namespace ExpressBooks.Infrastructure.Tests;

public class LicenseStoreTests
{
    [Fact]
    public void Activate_and_heartbeat_succeeds()
    {
        var tempPath = Path.Combine(Path.GetTempPath(), $"licenses-{Guid.NewGuid():N}.json");
        var repo = new LicenseRepository(tempPath);
        var store = new LicenseStore(repo);

        var activation = store.Activate(new ActivationRequest(
            ProductKey: "FIRM-TEST1234",
            CustomerNumber: "CUST-TEST",
            DeviceId: "DEV-1",
            Edition: "AccountantSuite",
            PlanCode: "FIRM",
            CompanyCountRequested: 10,
            RequestTrial: false,
            PayrollRequested: true,
            PayrollKey: "PAY-123",
            PayrollTier: "Payroll-10"));

        Assert.True(activation.Success);
        Assert.Equal(LicenseState.Active, activation.State);
        Assert.Equal(10, activation.DevicesAllowed);

        var heartbeat = store.Heartbeat(new HeartbeatRequest(activation.LicenseId, "DEV-1"));
        Assert.True(heartbeat.Success);
        Assert.Equal(LicenseState.Active, heartbeat.State);

        if (File.Exists(tempPath))
        {
            File.Delete(tempPath);
        }
    }
}
