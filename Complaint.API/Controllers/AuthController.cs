using Complaint.API.DTOs;
using Complaint.API.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Complaint.API.Controllers;

[ApiController]
[Route("api/auth")]
[EnableRateLimiting("auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _auth;

    public AuthController(IAuthService auth)
    {
        _auth = auth;
    }

    /// <summary>Send a 6-digit OTP to a citizen's mobile.</summary>
    [HttpPost("otp/request")]
    public async Task<IActionResult> RequestOtp([FromBody] OtpRequestDto dto, CancellationToken ct)
    {
        var result = await _auth.RequestOtpAsync(dto.Mobile, ct);

        return result.Status switch
        {
            OtpRequestStatus.Sent => Ok(new { expiresInSeconds = result.ExpiresInSeconds }),
            OtpRequestStatus.InvalidMobile => BadRequest(Error("INVALID_MOBILE", "Mobile must be 10 digits starting with 6 to 9.")),
            OtpRequestStatus.StaffAccount => StatusCode(StatusCodes.Status403Forbidden, Error("STAFF_ACCOUNT", "Staff log in with mobile and password.")),
            OtpRequestStatus.AccountDisabled => StatusCode(StatusCodes.Status403Forbidden, Error("ACCOUNT_DISABLED", "This account is disabled.")),
            OtpRequestStatus.TooSoon => TooMany("OTP_TOO_SOON", "Please wait before requesting another OTP.", result.RetryAfterSeconds),
            OtpRequestStatus.TooManyRequests => TooMany("OTP_LIMIT_REACHED", "Too many OTP requests for this number. Try again later.", result.RetryAfterSeconds),
            OtpRequestStatus.DeliveryUnavailable => StatusCode(StatusCodes.Status503ServiceUnavailable, Error("SMS_NOT_CONFIGURED", "SMS delivery is not configured.")),
            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }

    /// <summary>Verify the OTP. Creates the citizen account on first login.</summary>
    [HttpPost("otp/verify")]
    public async Task<IActionResult> VerifyOtp([FromBody] OtpVerifyDto dto, CancellationToken ct)
    {
        var result = await _auth.VerifyOtpAsync(dto.Mobile, dto.Code, dto.Name, ct);

        return result.Status switch
        {
            OtpVerifyStatus.Success => Ok(result.Auth),
            OtpVerifyStatus.InvalidMobile => BadRequest(Error("INVALID_MOBILE", "Mobile must be 10 digits starting with 6 to 9.")),
            OtpVerifyStatus.NoActiveCode => BadRequest(Error("OTP_NOT_REQUESTED", "No active OTP for this number. Request a new one.")),
            OtpVerifyStatus.Expired => BadRequest(Error("OTP_EXPIRED", "The OTP has expired. Request a new one.")),
            OtpVerifyStatus.InvalidCode => BadRequest(new ErrorResponseDto("OTP_INVALID", "Wrong OTP.", AttemptsLeft: result.AttemptsLeft)),
            OtpVerifyStatus.TooManyAttempts => StatusCode(StatusCodes.Status429TooManyRequests, Error("OTP_LOCKED", "Too many wrong tries. Request a new OTP.")),
            OtpVerifyStatus.StaffAccount => StatusCode(StatusCodes.Status403Forbidden, Error("STAFF_ACCOUNT", "Staff log in with mobile and password.")),
            OtpVerifyStatus.AccountDisabled => StatusCode(StatusCodes.Status403Forbidden, Error("ACCOUNT_DISABLED", "This account is disabled.")),
            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }

    /// <summary>Staff login with mobile and password.</summary>
    [HttpPost("staff/login")]
    public async Task<IActionResult> StaffLogin([FromBody] StaffLoginDto dto, CancellationToken ct)
    {
        var response = await _auth.StaffLoginAsync(dto.Mobile, dto.Password, ct);
        return response is null
            ? Unauthorized(Error("INVALID_CREDENTIALS", "Invalid mobile or password."))
            : Ok(response);
    }

    private static ErrorResponseDto Error(string code, string message) => new(code, message);

    private ObjectResult TooMany(string code, string message, int retryAfterSeconds)
    {
        Response.Headers.RetryAfter = retryAfterSeconds.ToString();
        return StatusCode(StatusCodes.Status429TooManyRequests, new ErrorResponseDto(code, message, RetryAfterSeconds: retryAfterSeconds));
    }
}
