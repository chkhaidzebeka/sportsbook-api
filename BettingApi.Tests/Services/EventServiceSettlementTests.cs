using BettingApi.Data;
using BettingApi.Dtos.Request;
using BettingApi.Exceptions;
using BettingApi.Models;
using BettingApi.Models.Enums;
using BettingApi.Repositories;
using BettingApi.Services;
using Moq;
using Shouldly;

namespace BettingApi.Tests.Services;

public class EventServiceSettlementTests
{
    private readonly Mock<IEventRepository> _eventRepo = new();
    private readonly Mock<IBetRepository> _betRepo = new();
    private readonly Mock<IWalletRepository> _walletRepo = new();
    private readonly EventService _sut;

    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    public EventServiceSettlementTests()
    {
        _unitOfWork.Setup(u => u.BeginTransactionAsync()).Returns(Task.CompletedTask);
        _unitOfWork.Setup(u => u.CommitAsync()).Returns(Task.CompletedTask);
        _unitOfWork.Setup(u => u.RollbackAsync()).Returns(Task.CompletedTask);

        _sut = new EventService(
            _eventRepo.Object,
            _betRepo.Object,
            _walletRepo.Object,
            _unitOfWork.Object);
    }


    private static Event MakeEvent(EventStatus status = EventStatus.Upcoming)
    {
        var selectionHome = new Selection { Id = 1, Name = "Chelsea", Odds = 2.10m };
        var selectionDraw = new Selection { Id = 2, Name = "Draw",    Odds = 3.40m };
        var selectionAway = new Selection { Id = 3, Name = "Arsenal", Odds = 3.20m };

        var selectionOver = new Selection { Id = 4, Name = "Over 2.5",  Odds = 1.85m };
        var selectionUnder = new Selection { Id = 5, Name = "Under 2.5", Odds = 1.95m };

        var matchResultMarket = new Market
        {
            Id = 1,
            Name = "Match Result",
            Selections = [selectionHome, selectionDraw, selectionAway]
        };

        var goalsMarket = new Market
        {
            Id = 2,
            Name = "Over/Under 2.5",
            Selections = [selectionOver, selectionUnder]
        };

        foreach (var s in matchResultMarket.Selections) s.Market = matchResultMarket;
        foreach (var s in goalsMarket.Selections)       s.Market = goalsMarket;

        return new Event
        {
            Id = 1,
            Name = "Chelsea vs Arsenal",
            Sport = "Football",
            Status = status,
            StartsAt = DateTime.UtcNow.AddDays(-1), // already started
            Markets = [matchResultMarket, goalsMarket]
        };
    }

    private static Bet MakePendingBet(int id, int selectionId, int userId, decimal stake, decimal odds) => new()
    {
        Id = id,
        UserAccountId = userId,
        SelectionId = selectionId,
        Stake = stake,
        OddsAtPlacement = odds,
        PotentialWin = stake * odds,
        Status = BetStatus.Pending
    };

    private static Wallet MakeWallet(int userId, decimal balance = 100m) => new()
    {
        Id = userId,
        UserAccountId = userId,
        Balance = balance
    };


    [Fact]
    public async Task SettleEvent_WinningBets_AreMarkedWonAndWalletCredited()
    {
        var ev = MakeEvent();
        var winningBet = MakePendingBet(id: 1, selectionId: 1, userId: 1, stake: 100m, odds: 2.10m);
        var wallet = MakeWallet(userId: 1, balance: 0m);

        _eventRepo.Setup(r => r.GetByIdWithMarketsAsync(1)).ReturnsAsync(ev);
        _betRepo.Setup(r => r.GetPendingBySelectionIdAsync(1)).ReturnsAsync([winningBet]);
        _betRepo.Setup(r => r.GetPendingBySelectionIdAsync(It.IsNotIn(1))).ReturnsAsync([]);
        _walletRepo.Setup(r => r.GetByUserIdAsync(1)).ReturnsAsync(wallet);

        var request = new SettleEventRequestDto
        {
            WinningSelectionIds = [1, 4] // Chelsea wins, Over 2.5
        };

        
        var result = await _sut.SettleEventAsync(1, request);

        
        winningBet.Status.ShouldBe(BetStatus.Won);
        result.Status.ShouldBe(EventStatus.Settled);

        _walletRepo.Verify(r => r.CreditBalanceAsync(wallet.Id, 210m), Times.Once);
        _walletRepo.Verify(r => r.AddTransactionAsync(It.Is<Transaction>(t =>
            t.Type == TransactionType.BetWin &&
            t.Amount == 210m &&
            t.WalletId == wallet.Id)), Times.Once);
    }

    [Fact]
    public async Task SettleEvent_LosingBets_AreMarkedLost()
    {
        var ev = MakeEvent();
        var losingBet = MakePendingBet(id: 2, selectionId: 2, userId: 2, stake: 50m, odds: 3.40m); // Draw

        _eventRepo.Setup(r => r.GetByIdWithMarketsAsync(1)).ReturnsAsync(ev);
        _betRepo.Setup(r => r.GetPendingBySelectionIdAsync(2)).ReturnsAsync([losingBet]);
        _betRepo.Setup(r => r.GetPendingBySelectionIdAsync(It.IsNotIn(2))).ReturnsAsync([]);

        var request = new SettleEventRequestDto
        {
            WinningSelectionIds = [1, 4] // Chelsea wins - Draw loses
        };

        
        await _sut.SettleEventAsync(1, request);

        
        losingBet.Status.ShouldBe(BetStatus.Lost);
        _walletRepo.Verify(r => r.CreditBalanceAsync(It.IsAny<int>(), It.IsAny<decimal>()), Times.Never);
    }

    [Fact]
    public async Task SettleEvent_MultipleBettorsOnWinningSeleciton_EachGetsPaidOut()
    {
        
        var ev = MakeEvent();
        var bet1 = MakePendingBet(id: 1, selectionId: 1, userId: 1, stake: 100m, odds: 2.10m);
        var bet2 = MakePendingBet(id: 2, selectionId: 1, userId: 2, stake: 200m, odds: 2.10m);
        var wallet1 = MakeWallet(userId: 1);
        var wallet2 = MakeWallet(userId: 2);

        _eventRepo.Setup(r => r.GetByIdWithMarketsAsync(1)).ReturnsAsync(ev);
        _betRepo.Setup(r => r.GetPendingBySelectionIdAsync(1)).ReturnsAsync([bet1, bet2]);
        _betRepo.Setup(r => r.GetPendingBySelectionIdAsync(It.IsNotIn(1))).ReturnsAsync([]);
        _walletRepo.Setup(r => r.GetByUserIdAsync(1)).ReturnsAsync(wallet1);
        _walletRepo.Setup(r => r.GetByUserIdAsync(2)).ReturnsAsync(wallet2);

        var request = new SettleEventRequestDto { WinningSelectionIds = [1, 4] };

        await _sut.SettleEventAsync(1, request);

        bet1.Status.ShouldBe(BetStatus.Won);
        bet2.Status.ShouldBe(BetStatus.Won);
        _walletRepo.Verify(r => r.CreditBalanceAsync(wallet1.Id, 210m), Times.Once);
        _walletRepo.Verify(r => r.CreditBalanceAsync(wallet2.Id, 420m), Times.Once); // 200 * 2.10
    }

    [Fact]
    public async Task SettleEvent_WinningSelectionsFlagged_LosingSelectionsNotFlagged()
    {
        
        var ev = MakeEvent();
        _eventRepo.Setup(r => r.GetByIdWithMarketsAsync(1)).ReturnsAsync(ev);
        _betRepo.Setup(r => r.GetPendingBySelectionIdAsync(It.IsAny<int>())).ReturnsAsync([]);

        var request = new SettleEventRequestDto { WinningSelectionIds = [1, 4] };

        
        await _sut.SettleEventAsync(1, request);

        var allSelections = ev.Markets.SelectMany(m => m.Selections).ToList();
        allSelections.First(s => s.Id == 1).IsWinner.ShouldBeTrue();   // Chelsea
        allSelections.First(s => s.Id == 4).IsWinner.ShouldBeTrue();   // Over 2.5
        allSelections.First(s => s.Id == 2).IsWinner.ShouldBeFalse();  // Draw
        allSelections.First(s => s.Id == 3).IsWinner.ShouldBeFalse();  // Arsenal
        allSelections.First(s => s.Id == 5).IsWinner.ShouldBeFalse();  // Under 2.5
    }

    [Fact]
    public async Task SettleEvent_NoBetsOnEvent_EventStillSettles()
    {
        
        var ev = MakeEvent();
        _eventRepo.Setup(r => r.GetByIdWithMarketsAsync(1)).ReturnsAsync(ev);
        _betRepo.Setup(r => r.GetPendingBySelectionIdAsync(It.IsAny<int>())).ReturnsAsync([]);

        var request = new SettleEventRequestDto { WinningSelectionIds = [1, 4] };

        
        var result = await _sut.SettleEventAsync(1, request);

        
        result.Status.ShouldBe(EventStatus.Settled);
        _walletRepo.Verify(r => r.CreditBalanceAsync(It.IsAny<int>(), It.IsAny<decimal>()), Times.Never);
    }


    [Fact]
    public async Task SettleEvent_AlreadySettled_ThrowsDomainException()
    {
        var ev = MakeEvent(EventStatus.Settled);
        _eventRepo.Setup(r => r.GetByIdWithMarketsAsync(1)).ReturnsAsync(ev);

        var ex = await Assert.ThrowsAsync<DomainException>(
            () => _sut.SettleEventAsync(1, new SettleEventRequestDto { WinningSelectionIds = [1, 4] }));

        ex.Message.ShouldContain("already settled");
    }

    [Fact]
    public async Task SettleEvent_CancelledEvent_ThrowsDomainException()
    {
        var ev = MakeEvent(EventStatus.Cancelled);
        _eventRepo.Setup(r => r.GetByIdWithMarketsAsync(1)).ReturnsAsync(ev);

        var ex = await Assert.ThrowsAsync<DomainException>(
            () => _sut.SettleEventAsync(1, new SettleEventRequestDto { WinningSelectionIds = [1, 4] }));

        ex.Message.ShouldContain("cancelled");
    }

    [Fact]
    public async Task SettleEvent_EventNotFound_ThrowsDomainException()
    {
        _eventRepo.Setup(r => r.GetByIdWithMarketsAsync(99)).ReturnsAsync((Event?)null);

        var ex = await Assert.ThrowsAsync<DomainException>(
            () => _sut.SettleEventAsync(99, new SettleEventRequestDto { WinningSelectionIds = [1] }));

        ex.Message.ShouldContain("not found");
    }

    [Fact]
    public async Task SettleEvent_SelectionNotBelongingToEvent_ThrowsDomainException()
    {
        var ev = MakeEvent();
        _eventRepo.Setup(r => r.GetByIdWithMarketsAsync(1)).ReturnsAsync(ev);

        var ex = await Assert.ThrowsAsync<DomainException>(
            () => _sut.SettleEventAsync(1, new SettleEventRequestDto { WinningSelectionIds = [999, 4] }));

        ex.Message.ShouldContain("999");
    }

    [Fact]
    public async Task SettleEvent_MissingWinnerForMarket_ThrowsDomainException()
    {
        var ev = MakeEvent();
        _eventRepo.Setup(r => r.GetByIdWithMarketsAsync(1)).ReturnsAsync(ev);

        var ex = await Assert.ThrowsAsync<DomainException>(
            () => _sut.SettleEventAsync(1, new SettleEventRequestDto { WinningSelectionIds = [1] }));

        ex.Message.ShouldContain("market");
    }

    [Fact]
    public async Task SettleEvent_TwoWinnersForSameMarket_ThrowsDomainException()
    {
        var ev = MakeEvent();
        _eventRepo.Setup(r => r.GetByIdWithMarketsAsync(1)).ReturnsAsync(ev);

        var ex = await Assert.ThrowsAsync<DomainException>(
            () => _sut.SettleEventAsync(1, new SettleEventRequestDto { WinningSelectionIds = [1, 2, 4] }));

        ex.Message.ShouldContain("more than one winning selection");
    }
}