namespace Complaint.API.Auth;

/// <summary>
/// JWT settings bound from the "Jwt" configuration section.
/// The key is never stored in a project file: it comes from user secrets
/// in development, or the Jwt__Key environment variable in production.
/// </summary>
public class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "ComplaintAPI";
    public string Audience { get; set; } = "ComplaintClient";
    public int ExpiryDays { get; set; } = 7;
}
