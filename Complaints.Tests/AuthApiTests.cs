using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Complaints.Tests;

public class AuthApiTests : IDisposable
{
    private const string CitizenMobile = "9876543210";

    private readonly ApiFactory _factory = new();
    private readonly HttpClient _client;

    public AuthApiTests()
    {
        _client = _factory.CreateClient();
    }

    public void Dispose()
    {
        _client.Dispose();
        _factory.Dispose();
    }

    private static async Task<JsonElement> JsonAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>())!;

    [Fact]
    public async Task CitizenOtpFlow_GivesTokenThatOpensMyComplaints()
    {
        var request = await _client.PostAsJsonAsync("/api/auth/otp/request", new { mobile = CitizenMobile });
        Assert.Equal(HttpStatusCode.OK, request.StatusCode);
        Assert.Equal(300, (await JsonAsync(request)).GetProperty("expiresInSeconds").GetInt32());

        var code = _factory.OtpSender.LastCode[CitizenMobile];
        var verify = await _client.PostAsJsonAsync("/api/auth/otp/verify", new { mobile = CitizenMobile, code, name = "Sita" });
        Assert.Equal(HttpStatusCode.OK, verify.StatusCode);

        var body = await JsonAsync(verify);
        Assert.Equal("Citizen", body.GetProperty("role").GetString());
        Assert.True(body.GetProperty("isNewUser").GetBoolean());
        var token = body.GetProperty("token").GetString();

        using var mine = new HttpRequestMessage(HttpMethod.Get, "/api/complaint/mine");
        mine.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var mineResponse = await _client.SendAsync(mine);

        Assert.Equal(HttpStatusCode.OK, mineResponse.StatusCode);
        Assert.Equal(0, (await JsonAsync(mineResponse)).GetArrayLength());
    }

    [Fact]
    public async Task SeededStateAdmin_CanLogIn()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/staff/login",
            new { mobile = ApiFactory.AdminMobile, password = ApiFactory.AdminPassword });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await JsonAsync(response);
        Assert.Equal("StateAdmin", body.GetProperty("role").GetString());
        Assert.NotEqual(JsonValueKind.Null, body.GetProperty("adminUnitId").ValueKind);
    }

    [Fact]
    public async Task StaffLogin_WrongPassword_Returns401()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/staff/login",
            new { mobile = ApiFactory.AdminMobile, password = "wrong-password" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("INVALID_CREDENTIALS", (await JsonAsync(response)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task StaffMobile_OtpRequest_Returns403()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/otp/request", new { mobile = ApiFactory.AdminMobile });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal("STAFF_ACCOUNT", (await JsonAsync(response)).GetProperty("code").GetString());
    }

    [Theory]
    [InlineData("12345")]
    [InlineData("5876543210")]
    [InlineData("98765abcde")]
    public async Task BadMobile_Returns400(string mobile)
    {
        var response = await _client.PostAsJsonAsync("/api/auth/otp/request", new { mobile });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task WrongOtp_Returns400_WithAttemptsLeft()
    {
        await _client.PostAsJsonAsync("/api/auth/otp/request", new { mobile = CitizenMobile });
        var code = _factory.OtpSender.LastCode[CitizenMobile];
        var wrong = code == "000000" ? "111111" : "000000";

        var response = await _client.PostAsJsonAsync("/api/auth/otp/verify", new { mobile = CitizenMobile, code = wrong });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await JsonAsync(response);
        Assert.Equal("OTP_INVALID", body.GetProperty("code").GetString());
        Assert.Equal(2, body.GetProperty("attemptsLeft").GetInt32());
    }

    [Fact]
    public async Task SecondRequestTooSoon_Returns429_WithRetryAfter()
    {
        await _client.PostAsJsonAsync("/api/auth/otp/request", new { mobile = CitizenMobile });
        var response = await _client.PostAsJsonAsync("/api/auth/otp/request", new { mobile = CitizenMobile });

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.True(response.Headers.RetryAfter is not null);
        Assert.Equal("OTP_TOO_SOON", (await JsonAsync(response)).GetProperty("code").GetString());
    }

    [Fact]
    public async Task MyComplaints_WithoutToken_Returns401()
    {
        var response = await _client.GetAsync("/api/complaint/mine");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task StaffToken_CannotOpenCitizenOnlyEndpoint()
    {
        var login = await _client.PostAsJsonAsync("/api/auth/staff/login",
            new { mobile = ApiFactory.AdminMobile, password = ApiFactory.AdminPassword });
        var token = (await JsonAsync(login)).GetProperty("token").GetString();

        using var mine = new HttpRequestMessage(HttpMethod.Get, "/api/complaint/mine");
        mine.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var response = await _client.SendAsync(mine);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
