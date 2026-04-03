using BettingApi.Data;
using BettingApi.Dtos.Request;
using BettingApi.Dtos.Response;
using BettingApi.Exceptions;
using BettingApi.Models;
using BettingApi.Models.Enums;
using BettingApi.Repositories;

namespace BettingApi.Services;

public class EventService(
    IEventRepository eventRepository,
    IBetRepository betRepository,
    IWalletRepository walletRepository,
    IUnitOfWork unitOfWork) : IEventService
{
    public async Task<EventResponseDto> CreateAsync(CreateEventRequestDto request)
    {
        if (request.StartsAt <= DateTime.UtcNow)
            throw new DomainException("Event start time must be in the future");

        if (request.Markets.Count == 0)
            throw new DomainException("Event must have at least one market");

        if (request.Markets.Any(m => m.Selections.Count < 2))
            throw new DomainException("Each market must have at least two selections");

        if (request.Markets.Any(m => m.Selections.Any(s => s.Odds <= 1)))
            throw new DomainException("Odds must be greater than 1");

        var ev = new Event
        {
            Name = request.Name,
            Sport = request.Sport,
            StartsAt = request.StartsAt,
            Markets = request.Markets.Select(m => new Market
            {
                Name = m.Name,
                Selections = m.Selections.Select(s => new Selection
                {
                    Name = s.Name,
                    Odds = s.Odds
                }).ToList()
            }).ToList()
        };

        await eventRepository.AddAsync(ev);
        await unitOfWork.SaveChangesAsync();

        return MapToDto(ev);
    }

    public async Task<List<EventResponseDto>> GetActiveEventsAsync()
    {
        var events = await eventRepository.GetActiveEventsAsync();
        return events.Select(MapToDto).ToList();
    }

    public async Task<EventResponseDto> GetByIdAsync(int id)
    {
        var ev = await eventRepository.GetByIdWithMarketsAsync(id)
            ?? throw new DomainException("Event not found", 404);

        return MapToDto(ev);
    }

    public async Task<EventResponseDto> SettleEventAsync(int eventId, SettleEventRequestDto request)
    {
        var ev = await eventRepository.GetByIdWithMarketsAsync(eventId)
            ?? throw new DomainException("Event not found", 404);

        if (ev.Status == EventStatus.Settled)
            throw new DomainException("Event is already settled");

        if (ev.Status == EventStatus.Cancelled)
            throw new DomainException("Cannot settle a cancelled event");

        var allSelectionIds = ev.Markets
            .SelectMany(m => m.Selections)
            .Select(s => s.Id)
            .ToHashSet();

        foreach (var winningId in request.WinningSelectionIds)
        {
            if (!allSelectionIds.Contains(winningId))
                throw new DomainException($"Selection {winningId} does not belong to this event");
        }

        var marketIds = ev.Markets.Select(m => m.Id).ToHashSet();
        var winningByMarket = ev.Markets
            .SelectMany(m => m.Selections)
            .Where(s => request.WinningSelectionIds.Contains(s.Id))
            .GroupBy(s => s.Market.Id)
            .ToDictionary(g => g.Key, g => g.ToList());

        foreach (var marketId in marketIds)
        {
            if (!winningByMarket.ContainsKey(marketId))
                throw new DomainException($"No winning selection provided for market {marketId}");

            if (winningByMarket[marketId].Count > 1)
                throw new DomainException($"Market {marketId} has more than one winning selection");
        }

        await unitOfWork.BeginTransactionAsync();
        try
        {
            foreach (var selection in ev.Markets.SelectMany(m => m.Selections))
                selection.IsWinner = request.WinningSelectionIds.Contains(selection.Id);

            await SettleBetsAsync(ev);

            ev.Status = EventStatus.Settled;

            await unitOfWork.CommitAsync();
        }
        catch
        {
            await unitOfWork.RollbackAsync();
            throw;
        }

        return MapToDto(ev);
    }

    private async Task SettleBetsAsync(Event ev)
    {
        foreach (var market in ev.Markets)
        {
            var winningSelectionId = market.Selections.First(s => s.IsWinner).Id;

            foreach (var selection in market.Selections)
            {
                var pendingBets = await betRepository.GetPendingBySelectionIdAsync(selection.Id);
                if (pendingBets.Count == 0) continue;

                foreach (var bet in pendingBets)
                {
                    if (selection.Id == winningSelectionId)
                        await PayoutBetAsync(bet);
                    else
                        bet.Status = BetStatus.Lost;
                }
            }
        }
    }

    private async Task PayoutBetAsync(Bet bet)
    {
        var wallet = await walletRepository.GetByUserIdAsync(bet.UserAccountId)
            ?? throw new DomainException($"Wallet not found for user {bet.UserAccountId}", 404);

        await walletRepository.CreditBalanceAsync(wallet.Id, bet.PotentialWin);

        await walletRepository.AddTransactionAsync(new Transaction
        {
            WalletId = wallet.Id,
            Amount = bet.PotentialWin,
            Type = TransactionType.BetWin,
            Reference = $"BET-WIN-{bet.Id}"
        });

        bet.Status = BetStatus.Won;
    }

    public static EventResponseDto MapToDto(Event ev) => new()
    {
        Id = ev.Id,
        Name = ev.Name,
        Sport = ev.Sport,
        StartsAt = ev.StartsAt,
        Status = ev.Status,
        CreatedAt = ev.CreatedAt,
        Markets = ev.Markets.Select(m => new MarketResponseDto
        {
            Id = m.Id,
            Name = m.Name,
            IsSuspended = m.IsSuspended,
            Selections = m.Selections.Select(s => new SelectionResponseDto
            {
                Id = s.Id,
                Name = s.Name,
                Odds = s.Odds,
                IsWinner = s.IsWinner
            }).ToList()
        }).ToList()
    };
}