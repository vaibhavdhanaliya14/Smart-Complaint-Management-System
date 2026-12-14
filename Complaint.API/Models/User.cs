using System.Text.Json.Serialization;

namespace Complaint.API.Models;

public class User
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    /// <summary>10-digit Indian mobile number; the main login id.</summary>
    public string Mobile { get; set; } = string.Empty;

    public string? Email { get; set; }

    /// <summary>Null for citizens, who log in with an OTP.</summary>
    [JsonIgnore]
    public string? PasswordHash { get; set; }

    public UserRole Role { get; set; } = UserRole.Citizen;

    /// <summary>The unit a staff member is posted to; null for citizens.</summary>
    public int? AdminUnitId { get; set; }
    public AdminUnit? AdminUnit { get; set; }

    /// <summary>"hi" or "en".</summary>
    public string PreferredLanguage { get; set; } = "hi";

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [JsonIgnore]
    public ICollection<ComplaintModel> Complaints { get; set; } = new List<ComplaintModel>();
}
