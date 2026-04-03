using BettingApi.Data;
using BettingApi.Models;
using BettingApi.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace BettingApi.Repositories;

public class BetRepository(AppDbContext context) : IBetRepository
{
    public async Task<Bet?> GetByIdAsync(int id)
        => await context.Bets
            .Include(b => b.Selection)
            .ThenInclude(s => s.Market)
            .ThenInclude(m => m.Event)
            .FirstOrDefaultAsync(b => b.Id == id);

    public async Task<Bet?> GetByIdempotencyKeyAsync(string key, int userId)
        => await context.Bets
            .Include(b => b.Selection)
            .ThenInclude(s => s.Market)
            .ThenInclude(m => m.Event)
            .FirstOrDefaultAsync(b => b.IdempotencyKey == key && b.UserAccountId == userId);

    public async Task<List<Bet>> GetByUserIdAsync(int userId)
        => await context.Bets
            .Include(b => b.Selection)
            .ThenInclude(s => s.Market)
            .ThenInclude(m => m.Event)
            .Where(b => b.UserAccountId == userId)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();

    public async Task<List<Bet>> GetPendingBySelectionIdAsync(int selectionId)
        => await context.Bets
            .Where(b => b.SelectionId == selectionId && b.Status == BetStatus.Pending)
            .ToListAsync();

    public async Task AddAsync(Bet bet)
        => await context.Bets.AddAsync(bet);

    public async Task SaveChangesAsync()
        => await context.SaveChangesAsync();
}