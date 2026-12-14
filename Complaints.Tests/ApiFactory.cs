using Complaint.API.Auth;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Complaints.Tests;

/// <summary>
/// Runs the real app against a private in-memory SQLite database.
/// Environment "Testing" keeps developer user secrets out; settings below replace them.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string AdminMobile = "9000000009";
    public const string AdminPassword = "Api-Test-Password-1";

    private readonly string _connectionString = $"Data Source=file:api{Guid.NewGuid():N}?mode=memory&cache=shared";
    private readonly SqliteConnection _keepAlive;

    public CapturingOtpSender OtpSender { get; } = new();

    public ApiFactory()
    {
        // A shared in-memory database lives as long as one connection to it is open.
        _keepAlive = new SqliteConnection(_connectionString);
        _keepAlive.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", _connectionString);
        builder.UseSetting("Jwt:Key", "ApiTestingSecretKeyWithAtLeast32BytesLength123456!");
        builder.UseSetting("Seed:StateAdmin:Mobile", AdminMobile);
        builder.UseSetting("Seed:StateAdmin:Password", AdminPassword);

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IOtpSender>();
            services.AddSingleton<IOtpSender>(OtpSender);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            _keepAlive.Dispose();
        }
    }
}
