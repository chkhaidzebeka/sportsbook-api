using BettingApi.Data;
using BettingApi.Models;
using Microsoft.EntityFrameworkCore;

namespace BettingApi.Repositories;

public class UserAccountRepository(AppDbContext context) : IUserAccountRepository
{
    public async Task<UserAccount?> GetByIdAsync(int id)
        => await context.UserAccounts.FindAsync(id);

    public async Task<UserAccount?> GetByUsernameAsync(string username)
        => await context.UserAccounts.FirstOrDefaultAsync(u => u.Username == username);

    public async Task<List<UserAccount>> GetAllAsync()
        => await context.UserAccounts.AsNoTracking().ToListAsync();

    public async Task AddAsync(UserAccount account)
        => await context.UserAccounts.AddAsync(account);

    public async Task DeleteAsync(UserAccount account)
        => context.UserAccounts.Remove(account);

    public async Task SaveChangesAsync()
        => await context.SaveChangesAsync();
}