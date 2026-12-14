namespace Complaint.API.Auth;

/// <summary>OTP rules, bound from the "Otp" configuration section.</summary>
public class OtpOptions
{
    public const string SectionName = "Otp";

    public int ExpiryMinutes { get; set; } = 5;
    public int MaxAttempts { get; set; } = 3;
    public int ResendCooldownSeconds { get; set; } = 60;
    public int MaxRequestsPerWindow { get; set; } = 3;
    public int RequestWindowMinutes { get; set; } = 15;
}
