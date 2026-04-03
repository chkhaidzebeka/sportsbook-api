using BettingApi.Models;

namespace BettingApi.Repositories;

public interface ISelectionRepository
{
    Task<Selection?> GetByIdWithContextAsync(int id);
}