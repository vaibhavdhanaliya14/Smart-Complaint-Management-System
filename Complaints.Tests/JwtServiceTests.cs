using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Complaint.API.Auth;
using Complaint.API.Models;
using Microsoft.Extensions.Options;

namespace Complaints.Tests;

public class JwtServiceTests
{
    private static JwtService CreateService() => new(Options.Create(new JwtOptions
    {
        Key = "UnitTestingSecretKeyWithAtLeast32BytesLength123456!",
        Issuer = "ComplaintAPI",
        Audience = "ComplaintClient"
    }));

    private static JwtSecurityToken Read(string token) => new JwtSecurityTokenHandler().ReadJwtToken(token);

    [Fact]
    public void Token_CarriesMobileRoleAndUnit_ForStaff()
    {
        var user = new User { Id = 7, Name = "Inspector", Mobile = "9876543210", Role = UserRole.UnitInCharge, AdminUnitId = 42 };

        var token = Read(CreateService().GenerateToken(user).Token);

        Assert.Equal("7", token.Claims.Single(c => c.Type == ClaimTypes.NameIdentifier).Value);
        Assert.Equal("9876543210", token.Claims.Single(c => c.Type == ClaimTypes.MobilePhone).Value);
        Assert.Equal("UnitInCharge", token.Claims.Single(c => c.Type == ClaimTypes.Role).Value);
        Assert.Equal("42", token.Claims.Single(c => c.Type == JwtService.UnitIdClaim).Value);
    }

    [Fact]
    public void Token_HasNoUnitClaim_ForCitizen()
    {
        var user = new User { Id = 1, Name = "Citizen", Mobile = "9123456780", Role = UserRole.Citizen };

        var token = Read(CreateService().GenerateToken(user).Token);

        Assert.Equal("Citizen", token.Claims.Single(c => c.Type == ClaimTypes.Role).Value);
        Assert.DoesNotContain(token.Claims, c => c.Type == JwtService.UnitIdClaim);
    }
}
