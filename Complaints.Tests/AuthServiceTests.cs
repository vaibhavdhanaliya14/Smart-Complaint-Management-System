using Complaint.API.Auth;
using Complaint.API.Data;
using Complaint.API.Models;
using Complaint.API.Services;
using Complaint.API.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace Complaints.Tests;

public class AuthServiceTests : IDisposable
{
    private const string Mobile = "9876543210";

    private readonly TestDb _testDb = new();
    private readonly ApplicationDbContext _db;
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 12, 14, 10, 0, 0, TimeSpan.Zero));
    private readonly CapturingOtpSender _sender = new();
    private readonly AuthService _auth;

    public AuthServiceTests()
    {
        _db = _testDb.CreateContext();
        var jwt = new JwtService(Options.Create(new JwtOptions { Key = "UnitTestingSecretKeyWithAtLeast32BytesLength123456!" }));
        _auth = new AuthService(_db, jwt, _sender, Options.Create(new OtpOptions()), _time);
    }

    public void Dispose()
    {
        _db.Dispose();
        _testDb.Dispose();
    }

    private async Task<string> RequestCodeAsync(string mobile = Mobile)
    {
        var result = await _auth.RequestOtpAsync(mobile);
        Assert.Equal(OtpRequestStatus.Sent, result.Status);
        return _sender.LastCode[mobile];
    }

    private static string WrongCode(string code) => code == "000000" ? "111111" : "000000";

    // ---- Request ----

    [Fact]
    public async Task Request_SendsSixDigitCode_AndStoresOnlyHash()
    {
        var code = await RequestCodeAsync();

        Assert.Matches("^[0-9]{6}$", code);
        var stored = await _db.OtpCodes.SingleAsync();
        Assert.NotEqual(code, stored.CodeHash);
        Assert.DoesNotContain(code, stored.CodeHash);
        Assert.Equal(_time.GetUtcNow().UtcDateTime.AddMinutes(5), stored.ExpiresAt);
    }

    [Fact]
    public async Task Request_InvalidMobile_IsRefused()
    {
        var result = await _auth.RequestOtpAsync("12345");
        Assert.Equal(OtpRequestStatus.InvalidMobile, result.Status);
        Assert.Empty(_sender.LastCode);
    }

    [Fact]
    public async Task Request_WithinCooldown_IsRefused()
    {
        await RequestCodeAsync();
        _time.Advance(TimeSpan.FromSeconds(30));

        var result = await _auth.RequestOtpAsync(Mobile);

        Assert.Equal(OtpRequestStatus.TooSoon, result.Status);
        Assert.Equal(30, result.RetryAfterSeconds);
    }

    [Fact]
    public async Task Request_FourthInWindow_IsRefused_ThenAllowedAfterWindow()
    {
        for (var i = 0; i < 3; i++)
        {
            await RequestCodeAsync();
            _time.Advance(TimeSpan.FromSeconds(61));
        }

        var fourth = await _auth.RequestOtpAsync(Mobile);
        Assert.Equal(OtpRequestStatus.TooManyRequests, fourth.Status);
        Assert.True(fourth.RetryAfterSeconds > 0);

        _time.Advance(TimeSpan.FromSeconds(fourth.RetryAfterSeconds));
        Assert.Equal(OtpRequestStatus.Sent, (await _auth.RequestOtpAsync(Mobile)).Status);
    }

    [Fact]
    public async Task Request_LimitIsPerMobile()
    {
        await RequestCodeAsync("9876543210");
        Assert.Equal(OtpRequestStatus.Sent, (await _auth.RequestOtpAsync("9123456780")).Status);
    }

    [Fact]
    public async Task Request_NewCode_CancelsOldCode()
    {
        var first = await RequestCodeAsync();
        _time.Advance(TimeSpan.FromSeconds(61));
        var second = await RequestCodeAsync();

        if (first != second)
        {
            var old = await _auth.VerifyOtpAsync(Mobile, first, null);
            Assert.Equal(OtpVerifyStatus.InvalidCode, old.Status);
        }
        Assert.Equal(OtpVerifyStatus.Success, (await _auth.VerifyOtpAsync(Mobile, second, null)).Status);
    }

    [Fact]
    public async Task Request_DeliveryUnavailable_LeavesNoCode()
    {
        var auth = new AuthService(_db, new JwtService(Options.Create(new JwtOptions { Key = new string('k', 40) })),
            new UnconfiguredOtpSender(), Options.Create(new OtpOptions()), _time);

        var result = await auth.RequestOtpAsync(Mobile);

        Assert.Equal(OtpRequestStatus.DeliveryUnavailable, result.Status);
        Assert.Equal(0, await _db.OtpCodes.CountAsync());
    }

    // ---- Verify ----

    [Fact]
    public async Task Verify_FirstLogin_CreatesCitizen_SecondReusesIt()
    {
        var code = await RequestCodeAsync();
        var first = await _auth.VerifyOtpAsync(Mobile, code, "  Ramesh  ");

        Assert.Equal(OtpVerifyStatus.Success, first.Status);
        Assert.True(first.Auth!.IsNewUser);
        Assert.Equal("Citizen", first.Auth.Role);
        Assert.Equal("Ramesh", first.Auth.Name);
        Assert.False(string.IsNullOrEmpty(first.Auth.Token));

        _time.Advance(TimeSpan.FromSeconds(61));
        var code2 = await RequestCodeAsync();
        var second = await _auth.VerifyOtpAsync(Mobile, code2, null);

        Assert.Equal(OtpVerifyStatus.Success, second.Status);
        Assert.False(second.Auth!.IsNewUser);
        Assert.Equal(first.Auth.UserId, second.Auth.UserId);
        Assert.Equal(1, await _db.Users.CountAsync());
    }

    [Fact]
    public async Task Verify_WithoutName_CreatesCitizenWithEmptyName()
    {
        var code = await RequestCodeAsync();
        var result = await _auth.VerifyOtpAsync(Mobile, code, null);

        Assert.Equal(OtpVerifyStatus.Success, result.Status);
        Assert.Equal(string.Empty, result.Auth!.Name);
    }

    [Fact]
    public async Task Verify_CodeWorksOnlyOnce()
    {
        var code = await RequestCodeAsync();
        Assert.Equal(OtpVerifyStatus.Success, (await _auth.VerifyOtpAsync(Mobile, code, null)).Status);
        Assert.Equal(OtpVerifyStatus.NoActiveCode, (await _auth.VerifyOtpAsync(Mobile, code, null)).Status);
    }

    [Fact]
    public async Task Verify_AfterFiveMinutes_IsExpired()
    {
        var code = await RequestCodeAsync();
        _time.Advance(TimeSpan.FromMinutes(5));

        Assert.Equal(OtpVerifyStatus.Expired, (await _auth.VerifyOtpAsync(Mobile, code, null)).Status);
    }

    [Fact]
    public async Task Verify_JustBeforeExpiry_Works()
    {
        var code = await RequestCodeAsync();
        _time.Advance(TimeSpan.FromMinutes(5) - TimeSpan.FromSeconds(1));

        Assert.Equal(OtpVerifyStatus.Success, (await _auth.VerifyOtpAsync(Mobile, code, null)).Status);
    }

    [Fact]
    public async Task Verify_ThreeWrongTries_LocksCode()
    {
        var code = await RequestCodeAsync();
        var wrong = WrongCode(code);

        var r1 = await _auth.VerifyOtpAsync(Mobile, wrong, null);
        var r2 = await _auth.VerifyOtpAsync(Mobile, wrong, null);
        var r3 = await _auth.VerifyOtpAsync(Mobile, wrong, null);

        Assert.Equal((OtpVerifyStatus.InvalidCode, 2), (r1.Status, r1.AttemptsLeft));
        Assert.Equal((OtpVerifyStatus.InvalidCode, 1), (r2.Status, r2.AttemptsLeft));
        Assert.Equal(OtpVerifyStatus.TooManyAttempts, r3.Status);

        // Even the right code is refused once locked.
        Assert.Equal(OtpVerifyStatus.TooManyAttempts, (await _auth.VerifyOtpAsync(Mobile, code, null)).Status);
        Assert.Equal(0, await _db.Users.CountAsync());
    }

    [Fact]
    public async Task Verify_RightCodeAfterTwoWrong_Works()
    {
        var code = await RequestCodeAsync();
        await _auth.VerifyOtpAsync(Mobile, WrongCode(code), null);
        await _auth.VerifyOtpAsync(Mobile, WrongCode(code), null);

        Assert.Equal(OtpVerifyStatus.Success, (await _auth.VerifyOtpAsync(Mobile, code, null)).Status);
    }

    [Fact]
    public async Task Verify_WithoutRequest_HasNoActiveCode()
    {
        Assert.Equal(OtpVerifyStatus.NoActiveCode, (await _auth.VerifyOtpAsync(Mobile, "123456", null)).Status);
    }

    // ---- Account checks ----

    [Fact]
    public async Task StaffMobile_CannotUseOtp()
    {
        _db.Users.Add(new User { Name = "Worker", Mobile = Mobile, Role = UserRole.Worker });
        await _db.SaveChangesAsync();

        Assert.Equal(OtpRequestStatus.StaffAccount, (await _auth.RequestOtpAsync(Mobile)).Status);
        Assert.Equal(OtpVerifyStatus.StaffAccount, (await _auth.VerifyOtpAsync(Mobile, "123456", null)).Status);
    }

    [Fact]
    public async Task DisabledCitizen_CannotUseOtp()
    {
        _db.Users.Add(new User { Name = "C", Mobile = Mobile, Role = UserRole.Citizen, IsActive = false });
        await _db.SaveChangesAsync();

        Assert.Equal(OtpRequestStatus.AccountDisabled, (await _auth.RequestOtpAsync(Mobile)).Status);
    }

    // ---- Staff login ----

    private async Task<User> AddStaffAsync(string password, UserRole role = UserRole.UnitInCharge, bool active = true)
    {
        var user = new User { Name = "Inspector", Mobile = Mobile, Role = role, IsActive = active };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, password);
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        return user;
    }

    [Fact]
    public async Task StaffLogin_RightPassword_ReturnsToken()
    {
        var staff = await AddStaffAsync("Correct-Pass-1");

        var result = await _auth.StaffLoginAsync(Mobile, "Correct-Pass-1");

        Assert.NotNull(result);
        Assert.Equal(staff.Id, result!.UserId);
        Assert.Equal("UnitInCharge", result.Role);
    }

    [Fact]
    public async Task StaffLogin_WrongPassword_Fails()
    {
        await AddStaffAsync("Correct-Pass-1");
        Assert.Null(await _auth.StaffLoginAsync(Mobile, "wrong"));
    }

    [Fact]
    public async Task StaffLogin_UnknownMobile_Fails()
    {
        Assert.Null(await _auth.StaffLoginAsync("9123456780", "anything"));
    }

    [Fact]
    public async Task StaffLogin_Inactive_Fails()
    {
        await AddStaffAsync("Correct-Pass-1", active: false);
        Assert.Null(await _auth.StaffLoginAsync(Mobile, "Correct-Pass-1"));
    }

    [Fact]
    public async Task StaffLogin_Citizen_Fails()
    {
        await AddStaffAsync("Correct-Pass-1", role: UserRole.Citizen);
        Assert.Null(await _auth.StaffLoginAsync(Mobile, "Correct-Pass-1"));
    }
}
