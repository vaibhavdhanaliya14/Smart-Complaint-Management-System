using Complaint.API.DTOs;

namespace Complaint.API.Services.Interfaces;

public enum OtpRequestStatus
{
    Sent,
    InvalidMobile,
    StaffAccount,
    AccountDisabled,
    TooSoon,
    TooManyRequests,
    DeliveryUnavailable
}

public record OtpRequestResult(OtpRequestStatus Status, int ExpiresInSeconds = 0, int RetryAfterSeconds = 0);

public enum OtpVerifyStatus
{
    Success,
    InvalidMobile,
    NoActiveCode,
    Expired,
    InvalidCode,
    TooManyAttempts,
    StaffAccount,
    AccountDisabled
}

public record OtpVerifyResult(OtpVerifyStatus Status, AuthResponseDto? Auth = null, int AttemptsLeft = 0);

public interface IAuthService
{
    Task<OtpRequestResult> RequestOtpAsync(string mobile, CancellationToken cancellationToken = default);
    Task<OtpVerifyResult> VerifyOtpAsync(string mobile, string code, string? name, CancellationToken cancellationToken = default);

    /// <summary>Null for any failure, so callers cannot tell which part was wrong.</summary>
    Task<AuthResponseDto?> StaffLoginAsync(string mobile, string password, CancellationToken cancellationToken = default);
}
