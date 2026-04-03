using BettingApi.Data;
using BettingApi.Dtos.Request;
using BettingApi.Dtos.Response;
using BettingApi.Exceptions;
using BettingApi.Models;
using BettingApi.Models.Enums;
using BettingApi.Repositories;

namespace BettingApi.Services;

public class WalletService(
    IWalletRepository walletRepository,
    IDepositRepository depositRepository,
    IUnitOfWork unitOfWork) : IWalletService
{
    private const decimal MinDeposit = 1m;
    private const decimal MaxDeposit = 10_000m;

    public async Task<WalletResponseDto> GetWalletAsync(int userId)
    {
        var wallet = await walletRepository.GetByUserIdAsync(userId)
                     ?? throw new DomainException("Wallet not found", 404);

        return MapToWalletDto(wallet);
    }

    public async Task<List<TransactionResponseDto>> GetTransactionsAsync(int userId)
    {
        var wallet = await walletRepository.GetByUserIdWithTransactionsAsync(userId)
            ?? throw new DomainException("Wallet not found", 404);

        return wallet.Transactions
            .Select(MapToTransactionDto)
            .ToList();
    }

    public async Task<DepositResponseDto> CreateDepositAsync(int userId, DepositRequestDto request)
    {
        // TODO: Maybe in DTO?
        if (request.Amount < MinDeposit || request.Amount > MaxDeposit)
            throw new DomainException($"Deposit amount must be between {MinDeposit} and {MaxDeposit}");

        var existing = await depositRepository.GetByIdempotencyKeyAsync(request.IdempotencyKey, userId);
        if (existing != null)
            return MapToDepositDto(existing);

        var deposit = new Deposit
        {
            Amount = request.Amount,
            IdempotencyKey = request.IdempotencyKey,
            ReferenceId = $"PAY-{Guid.NewGuid():N}"[..16].ToUpper(),
            UserAccountId = userId,
        };

        await depositRepository.AddAsync(deposit);
        await depositRepository.SaveChangesAsync();

        return MapToDepositDto(deposit);
    }

    public async Task<DepositResponseDto> AdminApproveDepositAsync(int depositId)
        => await ApproveDeposit(depositId, adminOverride: true);

    public async Task<List<DepositResponseDto>> GetDepositsAsync(int userId)
    {
        var deposits = await depositRepository.GetByUserIdAsync(userId);
        return deposits.Select(MapToDepositDto).ToList();
    }


    private async Task<DepositResponseDto> ApproveDeposit(
        int depositId, int? userId = null, bool adminOverride = false)
    {
        var deposit = await depositRepository.GetByIdAsync(depositId)
                      ?? throw new DomainException("Deposit not found", 404);

        if (!adminOverride && deposit.UserAccountId != userId)
            throw new DomainException("Deposit not found", 404);

        if (deposit.Status == DepositStatus.Completed)
            throw new DomainException("Deposit already completed");

        if (deposit.Status == DepositStatus.Failed)
            throw new DomainException("Deposit has failed and cannot be confirmed");

        var wallet = await walletRepository.GetByUserIdAsync(deposit.UserAccountId)
                     ?? throw new DomainException("Wallet not found", 404);

        await unitOfWork.BeginTransactionAsync();
        try
        {
            await walletRepository.CreditBalanceAsync(wallet.Id, deposit.Amount);

            await walletRepository.AddTransactionAsync(new Transaction
            {
                WalletId = wallet.Id,
                Amount = deposit.Amount,
                Type = TransactionType.Deposit,
                Reference = deposit.ReferenceId
            });

            deposit.Status = DepositStatus.Completed;
            deposit.CompletedAt = DateTime.UtcNow;

            await unitOfWork.CommitAsync(); // flush + commit
        }
        catch
        {
            await unitOfWork.RollbackAsync();
            throw;
        }

        return MapToDepositDto(deposit);
    }

    
    private static WalletResponseDto MapToWalletDto(Wallet wallet) => new()
    {
        Id = wallet.Id,
        Balance = wallet.Balance,
        CreatedAt = wallet.CreatedAt,
    };

    private static TransactionResponseDto MapToTransactionDto(Transaction t) => new()
    {
        Id = t.Id,
        Amount = t.Amount,
        Type = t.Type,
        Reference = t.Reference,
        CreatedAt = t.CreatedAt
    };

    private static DepositResponseDto MapToDepositDto(Deposit d) => new()
    {
        Id = d.Id,
        Amount = d.Amount,
        Status = d.Status,
        ReferenceId = d.ReferenceId,
        IdempotencyKey = d.IdempotencyKey,
        CreatedAt = d.CreatedAt,
        CompletedAt = d.CompletedAt
    };
}