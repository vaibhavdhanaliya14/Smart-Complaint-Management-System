namespace Complaint.API.Auth;

/// <summary>Delivers an OTP to a mobile number (SMS in production, server log in development).</summary>
public interface IOtpSender
{
    /// <exception cref="OtpDeliveryUnavailableException">When no delivery channel is configured.</exception>
    Task SendAsync(string mobile, string code, CancellationToken cancellationToken = default);
}

public class OtpDeliveryUnavailableException : Exception
{
    public OtpDeliveryUnavailableException(string message) : base(message) { }
}
