using BettingApi.Models;

namespace BettingApi.Repositories;

public interface IDepositRepository
{
    Task<Deposit?> GetByIdAsync(int id);
    Task<Deposit?> GetByIdempotencyKeyAsync(string key, int userId);
    Task<List<Deposit>> GetByUserIdAsync(int userId);
    Task AddAsync(Deposit deposit);
    Task SaveChangesAsync();
}