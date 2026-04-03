using Microsoft.EntityFrameworkCore.Storage;

namespace BettingApi.Data;

public class UnitOfWork(AppDbContext context) : IUnitOfWork
{
    private IDbContextTransaction? _transaction;

    public async Task BeginTransactionAsync()
        => _transaction = await context.Database.BeginTransactionAsync();

    public async Task CommitAsync()
    {
        await context.SaveChangesAsync();
        await _transaction!.CommitAsync();
    }

    public async Task RollbackAsync()
    {
        if (_transaction != null)
            await _transaction.RollbackAsync();
    }

    public async Task SaveChangesAsync()
        => await context.SaveChangesAsync();
}