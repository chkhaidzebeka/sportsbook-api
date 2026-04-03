using BettingApi.Models;

namespace BettingApi.Repositories;

public interface IWalletRepository
{
    Task<Wallet?> GetByUserIdAsync(int userId);
    Task<Wallet?> GetByUserIdWithTransactionsAsync(int userId);
    Task AddAsync(Wallet wallet);
    Task CreditBalanceAsync(int walletId, decimal amount);
    Task SaveChangesAsync();
    Task AddTransactionAsync(Transaction transaction);
    Task<bool> DebitBalanceAsync(int walletId, decimal amount);
}