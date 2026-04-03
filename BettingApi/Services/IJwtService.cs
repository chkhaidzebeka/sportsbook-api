using System.Security.Claims;

namespace BettingApi.Services;

public interface IJwtService
{
    string GenerateToken(Models.UserAccount user);
    string GenerateRefreshToken();
    ClaimsPrincipal? GetPrincipalForRefreshToken(string token);
}