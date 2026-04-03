using BettingApi.Data;
using BettingApi.Models;
using Microsoft.EntityFrameworkCore;

namespace BettingApi.Repositories;

public class SelectionRepository(AppDbContext context) : ISelectionRepository
{
    public async Task<Selection?> GetByIdWithContextAsync(int id)
        => await context.Selections
            .Include(s => s.Market)
            .ThenInclude(m => m.Event)
            .FirstOrDefaultAsync(s => s.Id == id);
}