namespace Complaint.API.Auth;

/// <summary>Development only: writes the OTP to the server log instead of sending an SMS.</summary>
public class ConsoleOtpSender : IOtpSender
{
    private readonly ILogger<ConsoleOtpSender> _logger;

    public ConsoleOtpSender(ILogger<ConsoleOtpSender> logger)
    {
        _logger = logger;
    }

    public Task SendAsync(string mobile, string code, CancellationToken cancellationToken = default)
    {
        _logger.LogWarning("DEVELOPMENT OTP for {Mobile}: {Code}", mobile, code);
        return Task.CompletedTask;
    }
}
