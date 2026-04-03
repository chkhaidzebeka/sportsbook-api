using BettingApi.Data;
using BettingApi.Models;
using Microsoft.EntityFrameworkCore;

namespace BettingApi.Repositories;

public class DepositRepository(AppDbContext context) : IDepositRepository
{
    public async Task<Deposit?> GetByIdAsync(int id)
        => await context.Deposits.FindAsync(id);

    public async Task<Deposit?> GetByIdempotencyKeyAsync(string key, int userId)
        => await context.Deposits.FirstOrDefaultAsync(
            d => d.IdempotencyKey == key && d.UserAccountId == userId);

    public async Task<List<Deposit>> GetByUserIdAsync(int userId)
        => await context.Deposits
            .Where(d => d.UserAccountId == userId)
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync();

    public async Task AddAsync(Deposit deposit)
        => await context.Deposits.AddAsync(deposit);

    public async Task SaveChangesAsync()
        => await context.SaveChangesAsync();
}