using System.ComponentModel.DataAnnotations;
using Complaint.API.Auth;

namespace Complaint.API.DTOs;

public class OtpRequestDto
{
    [Required]
    [RegularExpression(MobileNumber.Pattern, ErrorMessage = "Mobile must be 10 digits starting with 6 to 9.")]
    public string Mobile { get; set; } = string.Empty;
}

public class OtpVerifyDto
{
    [Required]
    [RegularExpression(MobileNumber.Pattern, ErrorMessage = "Mobile must be 10 digits starting with 6 to 9.")]
    public string Mobile { get; set; } = string.Empty;

    [Required]
    [RegularExpression("^[0-9]{6}$", ErrorMessage = "Code must be 6 digits.")]
    public string Code { get; set; } = string.Empty;

    /// <summary>Optional; saved on first login so the frontend can ask for it later.</summary>
    [StringLength(150)]
    public string? Name { get; set; }
}

public class StaffLoginDto
{
    [Required]
    [RegularExpression(MobileNumber.Pattern, ErrorMessage = "Mobile must be 10 digits starting with 6 to 9.")]
    public string Mobile { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}

public class AuthResponseDto
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public int UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public int? AdminUnitId { get; set; }
    public string PreferredLanguage { get; set; } = "hi";
    public bool IsNewUser { get; set; }
}

/// <summary>Error body. Code is stable for the frontend to translate; message is English for Swagger.</summary>
public record ErrorResponseDto(string Code, string Message, int? AttemptsLeft = null, int? RetryAfterSeconds = null);
