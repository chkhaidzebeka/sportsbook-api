using System.Security.Claims;
using BettingApi.Common;
using BettingApi.Dtos.Request;
using BettingApi.Dtos.Response;
using BettingApi.Models;
using BettingApi.Repositories;
using Microsoft.AspNetCore.Identity;

namespace BettingApi.Services;

public class AuthService(
    IUserAccountRepository userAccountRepository,
    IRefreshTokenRepository refreshTokenRepository,
    IConfiguration config,
    IJwtService jwtService,
    IPasswordHasher<UserAccount> passwordHasher) : IAuthService
{
    public async Task<Result<LoginResponseDto>> LoginAsync(LoginRequestDto request)
    {
        var user = await userAccountRepository.GetByUsernameAsync(request.Username);

        if (user == null)
            return Result<LoginResponseDto>.Failure("Invalid username or password", 401);

        var result = passwordHasher.VerifyHashedPassword(user, user.Password, request.Password);
        if (result == PasswordVerificationResult.Failed)
            return Result<LoginResponseDto>.Failure("Invalid username or password", 401);

        var accessToken = jwtService.GenerateToken(user);
        var refreshTokenValue = jwtService.GenerateRefreshToken();

        await refreshTokenRepository.AddAsync(new RefreshToken
        {
            Token = refreshTokenValue,
            ExpiryTime = DateTime.UtcNow.AddDays(7),
            UserAccountId = user.Id
        });
        await refreshTokenRepository.SaveChangesAsync();

        return Result<LoginResponseDto>.Success(BuildLoginResponse(user, accessToken, refreshTokenValue));
    }

    public async Task<Result<LoginResponseDto>> RefreshTokenAsync(RefreshTokenRequestDto request)
    {
        var principal = jwtService.GetPrincipalForRefreshToken(request.AccessToken);
        if (principal == null)
            return Result<LoginResponseDto>.Failure("Invalid access token", 401);

        var userId = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId == null)
            return Result<LoginResponseDto>.Failure("Invalid access token", 401);

        var refreshToken = await refreshTokenRepository.GetByTokenAsync(request.RefreshToken, userId);
        if (refreshToken == null)
            return Result<LoginResponseDto>.Failure("Invalid refresh token", 401);

        if (refreshToken.IsRevoked)
            return Result<LoginResponseDto>.Failure("Token revoked", 401);

        if (refreshToken.ExpiryTime <= DateTime.UtcNow)
            return Result<LoginResponseDto>.Failure("Token expired", 401);

        var user = refreshToken.UserAccount;
        var newAccessToken = jwtService.GenerateToken(user);
        var newRefreshTokenValue = jwtService.GenerateRefreshToken();

        refreshToken.IsRevoked = true;

        await refreshTokenRepository.AddAsync(new RefreshToken
        {
            Token = newRefreshTokenValue,
            ExpiryTime = DateTime.UtcNow.AddDays(7),
            UserAccountId = user.Id
        });
        await refreshTokenRepository.SaveChangesAsync();

        return Result<LoginResponseDto>.Success(BuildLoginResponse(user, newAccessToken, newRefreshTokenValue));
    }

    public async Task<bool> RevokeRefreshTokenAsync(string refreshToken)
    {
        var token = await refreshTokenRepository.GetByTokenAsync(refreshToken);
        if (token == null || token.IsRevoked)
            return false;

        token.IsRevoked = true;
        await refreshTokenRepository.SaveChangesAsync();
        return true;
    }

    public async Task<int> RevokeAllUserTokensAsync(int userId)
    {
        var tokens = await refreshTokenRepository.GetActiveTokensByUserIdAsync(userId);
        foreach (var token in tokens)
            token.IsRevoked = true;

        await refreshTokenRepository.SaveChangesAsync();
        return tokens.Count;
    }

    private LoginResponseDto BuildLoginResponse(UserAccount user, string accessToken, string refreshToken)
        => new()
        {
            Username = user.Username,
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresIn = int.Parse(config["JwtConfig:ExpiryInMinutes"] ?? "60")
        };
}