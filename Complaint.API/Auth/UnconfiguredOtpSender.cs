namespace Complaint.API.Auth;

/// <summary>
/// Used outside development until an SMS gateway is chosen. Never logs the code;
/// every send fails, so the OTP request endpoint answers 503.
/// </summary>
public class UnconfiguredOtpSender : IOtpSender
{
    public Task SendAsync(string mobile, string code, CancellationToken cancellationToken = default) =>
        throw new OtpDeliveryUnavailableException("SMS delivery is not configured.");
}
