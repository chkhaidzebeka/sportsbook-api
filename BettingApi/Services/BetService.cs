using BettingApi.Data;
using BettingApi.Dtos.Request;
using BettingApi.Dtos.Response;
using BettingApi.Exceptions;
using BettingApi.Models;
using BettingApi.Models.Enums;
using BettingApi.Repositories;

namespace BettingApi.Services;

public class BetService(
    IBetRepository betRepository,
    IWalletRepository walletRepository,
    ISelectionRepository selectionRepository,
    IUnitOfWork unitOfWork) : IBetService
{
    public async Task<BetResponseDto> PlaceBetAsync(int userId, PlaceBetRequestDto request)
    {
        var existing = await betRepository.GetByIdempotencyKeyAsync(request.IdempotencyKey, userId);
        if (existing != null)
            return MapToDto(existing);

        var selection = await selectionRepository.GetByIdWithContextAsync(request.SelectionId)
            ?? throw new DomainException("Selection not found", 404);

        var market = selection.Market;
        var ev = market.Event;

        if (ev.Status == EventStatus.Settled || ev.Status == EventStatus.Cancelled)
            throw new DomainException("Cannot bet on a settled or cancelled event");

        if (ev.StartsAt <= DateTime.UtcNow)
            throw new DomainException("Cannot bet on an event that has already started");

        if (market.IsSuspended)
            throw new DomainException("This market is currently suspended");

        var wallet = await walletRepository.GetByUserIdAsync(userId)
            ?? throw new DomainException("Wallet not found", 404);

        if (wallet.Balance < request.Stake)
            throw new DomainException("Insufficient balance");

        await unitOfWork.BeginTransactionAsync();
        try
        {
            var deducted = await walletRepository.DebitBalanceAsync(wallet.Id, request.Stake);
            if (!deducted)
                throw new DomainException("Insufficient balance");

            await walletRepository.AddTransactionAsync(new Transaction
            {
                WalletId = wallet.Id,
                Amount = -request.Stake,
                Type = TransactionType.BetPlacement,
                Reference = $"BET-{request.IdempotencyKey}"
            });

            var bet = new Bet
            {
                UserAccountId = userId,
                SelectionId = selection.Id,
                Stake = request.Stake,
                OddsAtPlacement = selection.Odds,
                PotentialWin = request.Stake * selection.Odds,
                IdempotencyKey = request.IdempotencyKey,
                Status = BetStatus.Pending
            };

            await betRepository.AddAsync(bet);
            await unitOfWork.CommitAsync();

            var saved = await betRepository.GetByIdAsync(bet.Id);
            return MapToDto(saved!);
        }
        catch
        {
            await unitOfWork.RollbackAsync();
            throw;
        }
    }

    public async Task<List<BetResponseDto>> GetUserBetsAsync(int userId)
    {
        var bets = await betRepository.GetByUserIdAsync(userId);
        return bets.Select(MapToDto).ToList();
    }

    public async Task<BetResponseDto> GetByIdAsync(int userId, int betId)
    {
        var bet = await betRepository.GetByIdAsync(betId)
            ?? throw new DomainException("Bet not found", 404);

        if (bet.UserAccountId != userId)
            throw new DomainException("Bet not found", 404);

        return MapToDto(bet);
    }

    public static BetResponseDto MapToDto(Bet bet) => new()
    {
        Id = bet.Id,
        Stake = bet.Stake,
        OddsAtPlacement = bet.OddsAtPlacement,
        PotentialWin = bet.PotentialWin,
        Status = bet.Status,
        IdempotencyKey = bet.IdempotencyKey,
        CreatedAt = bet.CreatedAt,
        SelectionId = bet.SelectionId,
        SelectionName = bet.Selection.Name,
        MarketName = bet.Selection.Market.Name,
        EventName = bet.Selection.Market.Event.Name
    };
}