using BettingApi.Models;

namespace BettingApi.Repositories;

public interface IRefreshTokenRepository
{
    Task<RefreshToken?> GetByTokenAsync(string token, string userId);
    Task<RefreshToken?> GetByTokenAsync(string token);
    Task<List<RefreshToken>> GetActiveTokensByUserIdAsync(int userId);
    Task AddAsync(RefreshToken token);
    Task SaveChangesAsync();
}