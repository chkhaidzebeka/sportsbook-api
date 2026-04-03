using BettingApi.Models;

namespace BettingApi.Repositories;

public interface IUserAccountRepository
{
    Task<UserAccount?> GetByIdAsync(int id);
    Task<UserAccount?> GetByUsernameAsync(string username);
    Task<List<UserAccount>> GetAllAsync();
    Task AddAsync(UserAccount account);
    Task DeleteAsync(UserAccount account);
    Task SaveChangesAsync();
}