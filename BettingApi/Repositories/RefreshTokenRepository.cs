using BettingApi.Data;
using BettingApi.Models;
using Microsoft.EntityFrameworkCore;

namespace BettingApi.Repositories;

public class RefreshTokenRepository(AppDbContext context) : IRefreshTokenRepository
{
    public async Task<RefreshToken?> GetByTokenAsync(string token, string userId)
        => await context.RefreshTokens
            .Include(rt => rt.UserAccount)
            .FirstOrDefaultAsync(rt => rt.Token == token && rt.UserAccountId.ToString() == userId);

    public async Task<RefreshToken?> GetByTokenAsync(string token)
        => await context.RefreshTokens.FirstOrDefaultAsync(rt => rt.Token == token);

    public async Task<List<RefreshToken>> GetActiveTokensByUserIdAsync(int userId)
        => await context.RefreshTokens
            .Where(rt => rt.UserAccountId == userId && !rt.IsRevoked)
            .ToListAsync();

    public async Task AddAsync(RefreshToken token)
        => await context.RefreshTokens.AddAsync(token);

    public async Task SaveChangesAsync()
        => await context.SaveChangesAsync();
}