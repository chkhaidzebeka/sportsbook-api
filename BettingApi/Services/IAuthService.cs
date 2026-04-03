using BettingApi.Common;
using BettingApi.Dtos.Request;
using BettingApi.Dtos.Response;

namespace BettingApi.Services;

public interface IAuthService
{
    Task<Result<LoginResponseDto>> LoginAsync(LoginRequestDto request);
    Task<Result<LoginResponseDto>> RefreshTokenAsync(RefreshTokenRequestDto request);
    Task<bool> RevokeRefreshTokenAsync(string refreshToken);
    Task<int> RevokeAllUserTokensAsync(int userId);
}
