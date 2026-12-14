namespace Complaint.API.Models;

/// <summary>
/// A one-time login code sent to a citizen's mobile. Only a hash of the code is stored.
/// </summary>
public class OtpCode
{
    public int Id { get; set; }
    public string Mobile { get; set; } = string.Empty;
    public string CodeHash { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }

    /// <summary>Wrong tries so far.</summary>
    public int Attempts { get; set; }

    /// <summary>Set when the code is used, or cancelled by a newer request.</summary>
    public DateTime? ConsumedAt { get; set; }
}
