using Complaint.API.Models;

namespace Complaint.API.Auth;

public record JwtToken(string Token, DateTime ExpiresAt);

public interface IJwtService
{
    JwtToken GenerateToken(User user);
}
