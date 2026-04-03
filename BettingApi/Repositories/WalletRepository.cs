using BettingApi.Data;
using BettingApi.Models;
using Microsoft.EntityFrameworkCore;

namespace BettingApi.Repositories;

public class WalletRepository(AppDbContext context) : IWalletRepository
{
    public async Task<Wallet?> GetByUserIdAsync(int userId)
        => await context.Wallets.FirstOrDefaultAsync(w => w.UserAccountId == userId);

    public async Task<Wallet?> GetByUserIdWithTransactionsAsync(int userId)
        => await context.Wallets
            .Include(w => w.Transactions.OrderByDescending(t => t.CreatedAt))
            .FirstOrDefaultAsync(w => w.UserAccountId == userId);

    public async Task AddAsync(Wallet wallet)
        => await context.Wallets.AddAsync(wallet);

    public async Task CreditBalanceAsync(int walletId, decimal amount)
        => await context.Database.ExecuteSqlRawAsync(
            "UPDATE \"Wallets\" SET \"Balance\" = \"Balance\" + {0} WHERE \"Id\" = {1}",
            amount, walletId);

    public async Task SaveChangesAsync()
        => await context.SaveChangesAsync();
    
    public async Task AddTransactionAsync(Transaction transaction)
        => await context.Transactions.AddAsync(transaction);
    
    public async Task<bool> DebitBalanceAsync(int walletId, decimal amount)
    {
        var rows = await context.Database.ExecuteSqlRawAsync(
            "UPDATE \"Wallets\" SET \"Balance\" = \"Balance\" - {0} WHERE \"Id\" = {1} AND \"Balance\" >= {0}",
            amount, walletId);

        return rows > 0; // 0 rows affected = balance was insufficient
    }
}