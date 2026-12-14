using System.Collections.Concurrent;
using Complaint.API.Auth;

namespace Complaints.Tests;

/// <summary>Test OTP sender: keeps the last code sent to each mobile.</summary>
public sealed class CapturingOtpSender : IOtpSender
{
    public ConcurrentDictionary<string, string> LastCode { get; } = new();

    public Task SendAsync(string mobile, string code, CancellationToken cancellationToken = default)
    {
        LastCode[mobile] = code;
        return Task.CompletedTask;
    }
}
