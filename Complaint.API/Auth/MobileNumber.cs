namespace Complaint.API.Auth;

public static class MobileNumber
{
    /// <summary>Regex for DTO validation: 10 digits, first digit 6 to 9.</summary>
    public const string Pattern = "^[6-9][0-9]{9}$";

    /// <summary>10 digits, first digit 6 to 9.</summary>
    public static bool IsValid(string? mobile) =>
        mobile is { Length: 10 } && mobile[0] is >= '6' and <= '9' && mobile.All(char.IsAsciiDigit);
}
