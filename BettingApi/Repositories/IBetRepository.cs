using BettingApi.Models;

namespace BettingApi.Repositories;

public interface IBetRepository
{
    Task<Bet?> GetByIdAsync(int id);
    Task<Bet?> GetByIdempotencyKeyAsync(string key, int userId);
    Task<List<Bet>> GetByUserIdAsync(int userId);
    Task<List<Bet>> GetPendingBySelectionIdAsync(int selectionId);
    Task AddAsync(Bet bet);
    Task SaveChangesAsync();
}