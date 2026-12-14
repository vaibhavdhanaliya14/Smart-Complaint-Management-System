using Complaint.API.Models;

namespace Complaint.API.Auth;

public interface IJwtService
{
    string GenerateToken(User user);
}

