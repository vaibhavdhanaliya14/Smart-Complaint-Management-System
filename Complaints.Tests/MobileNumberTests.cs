using System.Text.RegularExpressions;
using Complaint.API.Auth;

namespace Complaints.Tests;

public class MobileNumberTests
{
    [Theory]
    [InlineData("9876543210", true)]
    [InlineData("6000000000", true)]
    [InlineData("5876543210", false)]
    [InlineData("987654321", false)]
    [InlineData("98765432100", false)]
    [InlineData("98765a3210", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsValid_AndPattern_Agree(string? mobile, bool expected)
    {
        Assert.Equal(expected, MobileNumber.IsValid(mobile));
        Assert.Equal(expected, mobile is not null && Regex.IsMatch(mobile, MobileNumber.Pattern));
    }
}
