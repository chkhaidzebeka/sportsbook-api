using BettingApi.Models;

namespace BettingApi.Repositories;

public interface IEventRepository
{
    Task<Event?> GetByIdAsync(int id);
    Task<Event?> GetByIdWithMarketsAsync(int id);
    Task<List<Event>> GetActiveEventsAsync();
    Task AddAsync(Event e);
    Task SaveChangesAsync();
}