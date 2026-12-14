using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Complaint.API.Models;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Complaint.API.Auth;

public class JwtService : IJwtService
{
    /// <summary>Claim holding the id of the unit a staff member is posted to.</summary>
    public const string UnitIdClaim = "unit_id";

    private readonly JwtOptions _options;

    public JwtService(IOptions<JwtOptions> options)
    {
        _options = options.Value;
    }

    public JwtToken GenerateToken(User user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Key));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.MobilePhone, user.Mobile),
            new(ClaimTypes.Name, user.Name),
            new(ClaimTypes.Role, user.Role.ToString())
        };

        if (user.AdminUnitId is int unitId)
        {
            claims.Add(new Claim(UnitIdClaim, unitId.ToString()));
        }

        var expiresAt = DateTime.UtcNow.AddDays(_options.ExpiryDays);
        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            expires: expiresAt,
            signingCredentials: creds);

        return new JwtToken(new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
