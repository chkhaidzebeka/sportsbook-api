using BettingApi.Data;
using BettingApi.Models;
using BettingApi.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace BettingApi.Repositories;

public class EventRepository(AppDbContext context) : IEventRepository
{
    public async Task<Event?> GetByIdAsync(int id)
        => await context.Events.FindAsync(id);

    public async Task<Event?> GetByIdWithMarketsAsync(int id)
        => await context.Events
            .Include(e => e.Markets)
            .ThenInclude(m => m.Selections)
            .FirstOrDefaultAsync(e => e.Id == id);

    public async Task<List<Event>> GetActiveEventsAsync()
        => await context.Events
            .Include(e => e.Markets)
            .ThenInclude(m => m.Selections)
            .Where(e => e.Status == EventStatus.Upcoming || e.Status == EventStatus.Live)
            .OrderBy(e => e.StartsAt)
            .ToListAsync();

    public async Task AddAsync(Event e)
        => await context.Events.AddAsync(e);

    public async Task SaveChangesAsync()
        => await context.SaveChangesAsync();
}