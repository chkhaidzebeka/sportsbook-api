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

public class BetServiceTests
{
    private readonly Mock<IBetRepository> _betRepo = new();
    private readonly Mock<IWalletRepository> _walletRepo = new();
    private readonly Mock<ISelectionRepository> _selectionRepo = new();
    private readonly BetService _sut;
    

    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    public BetServiceTests()
    {
        _unitOfWork.Setup(u => u.BeginTransactionAsync()).Returns(Task.CompletedTask);
        _unitOfWork.Setup(u => u.CommitAsync()).Returns(Task.CompletedTask);
        _unitOfWork.Setup(u => u.RollbackAsync()).Returns(Task.CompletedTask);

        _sut = new BetService(
            _betRepo.Object,
            _walletRepo.Object,
            _selectionRepo.Object,
            _unitOfWork.Object);
    }

    private static Selection MakeSelection(
        EventStatus eventStatus = EventStatus.Upcoming,
        bool marketSuspended = false,
        DateTime? startsAt = null) => new()
    {
        Id = 1,
        Name = "Chelsea",
        Odds = 2.50m,
        Market = new Market
        {
            Id = 1,
            Name = "Match Result",
            IsSuspended = marketSuspended,
            Event = new Event
            {
                Id = 1,
                Name = "Chelsea vs Arsenal",
                Sport = "Football",
                Status = eventStatus,
                StartsAt = startsAt ?? DateTime.UtcNow.AddDays(1)
            }
        }
    };

    private static Wallet MakeWallet(decimal balance = 500m) => new()
    {
        Id = 1,
        UserAccountId = 1,
        Balance = balance
    };

    private static PlaceBetRequestDto MakeRequest(decimal stake = 50m) => new()
    {
        SelectionId = 1,
        Stake = stake,
        IdempotencyKey = Guid.NewGuid().ToString()
    };


    [Fact]
    public async Task PlaceBet_SameIdempotencyKey_ReturnsSameBet()
    {
        var request = MakeRequest();
        var existingBet = new Bet
        {
            Id = 99,
            IdempotencyKey = request.IdempotencyKey,
            UserAccountId = 1,
            Stake = request.Stake,
            OddsAtPlacement = 2.50m,
            PotentialWin = 125m,
            Status = BetStatus.Pending,
            Selection = MakeSelection()
        };
        existingBet.Selection.Market.Selections = [existingBet.Selection];

        _betRepo
            .Setup(r => r.GetByIdempotencyKeyAsync(request.IdempotencyKey, 1))
            .ReturnsAsync(existingBet);

        var result = await _sut.PlaceBetAsync(1, request);

        result.Id.ShouldBe(99);
        _walletRepo.Verify(r => r.DebitBalanceAsync(It.IsAny<int>(), It.IsAny<decimal>()), Times.Never);
    }


    [Fact]
    public async Task PlaceBet_ValidRequest_CreatesBetAndDebitsWallet()
    {
        var request = MakeRequest(stake: 100m);
        var selection = MakeSelection();
        var wallet = MakeWallet(balance: 500m);

        _betRepo.Setup(r => r.GetByIdempotencyKeyAsync(request.IdempotencyKey, 1))
            .ReturnsAsync((Bet?)null);

        _selectionRepo.Setup(r => r.GetByIdWithContextAsync(1))
            .ReturnsAsync(selection);

        _walletRepo.Setup(r => r.GetByUserIdAsync(1))
            .ReturnsAsync(wallet);

        _walletRepo.Setup(r => r.DebitBalanceAsync(wallet.Id, request.Stake))
            .ReturnsAsync(true);

        Bet? savedBet = null;
        _betRepo.Setup(r => r.AddAsync(It.IsAny<Bet>()))
            .Callback<Bet>(b => savedBet = b)
            .Returns(Task.CompletedTask);

        _betRepo.Setup(r => r.GetByIdAsync(It.IsAny<int>()))
            .ReturnsAsync(() =>
            {
                savedBet!.Selection = selection;
                return savedBet;
            });

        var result = await _sut.PlaceBetAsync(1, request);

        savedBet.ShouldNotBeNull();
        savedBet!.Stake.ShouldBe(100m);
        savedBet.OddsAtPlacement.ShouldBe(2.50m);
        savedBet.PotentialWin.ShouldBe(250m);
        savedBet.Status.ShouldBe(BetStatus.Pending);

        _walletRepo.Verify(r => r.DebitBalanceAsync(wallet.Id, 100m), Times.Once);
        _walletRepo.Verify(r => r.AddTransactionAsync(It.Is<Transaction>(t =>
            t.Type == TransactionType.BetPlacement &&
            t.Amount == -100m)), Times.Once);
    }

    [Fact]
    public async Task PlaceBet_OddsSnapshotted_IndependentOfFutureOddsChange()
    {
        var request = MakeRequest(stake: 50m);
        var selection = MakeSelection();
        var wallet = MakeWallet();

        _betRepo.Setup(r => r.GetByIdempotencyKeyAsync(It.IsAny<string>(), It.IsAny<int>()))
            .ReturnsAsync((Bet?)null);
        _selectionRepo.Setup(r => r.GetByIdWithContextAsync(1)).ReturnsAsync(selection);
        _walletRepo.Setup(r => r.GetByUserIdAsync(1)).ReturnsAsync(wallet);
        _walletRepo.Setup(r => r.DebitBalanceAsync(It.IsAny<int>(), It.IsAny<decimal>()))
            .ReturnsAsync(true);

        Bet? savedBet = null;
        _betRepo.Setup(r => r.AddAsync(It.IsAny<Bet>()))
            .Callback<Bet>(b => savedBet = b)
            .Returns(Task.CompletedTask);
        _betRepo.Setup(r => r.GetByIdAsync(It.IsAny<int>()))
            .ReturnsAsync(() =>
            {
                savedBet!.Selection = selection;
                return savedBet;
            });

        await _sut.PlaceBetAsync(1, request);

        selection.Odds = 1.20m;

        savedBet!.OddsAtPlacement.ShouldBe(2.50m);
        savedBet.PotentialWin.ShouldBe(125m);
    }


    [Fact]
    public async Task PlaceBet_InsufficientBalance_ThrowsDomainException()
    {
        var request = MakeRequest(stake: 1000m);
        var selection = MakeSelection();
        var wallet = MakeWallet(balance: 50m);

        _betRepo.Setup(r => r.GetByIdempotencyKeyAsync(It.IsAny<string>(), It.IsAny<int>()))
            .ReturnsAsync((Bet?)null);
        _selectionRepo.Setup(r => r.GetByIdWithContextAsync(1)).ReturnsAsync(selection);
        _walletRepo.Setup(r => r.GetByUserIdAsync(1)).ReturnsAsync(wallet);
        _walletRepo.Setup(r => r.DebitBalanceAsync(It.IsAny<int>(), It.IsAny<decimal>()))
            .ReturnsAsync(false);

        var act = () => _sut.PlaceBetAsync(1, request);

        await Should.ThrowAsync<DomainException>(act);
    }

    [Fact]
    public async Task PlaceBet_SettledEvent_ThrowsDomainException()
    {
        var request = MakeRequest();
        var selection = MakeSelection(eventStatus: EventStatus.Settled);

        _betRepo.Setup(r => r.GetByIdempotencyKeyAsync(It.IsAny<string>(), It.IsAny<int>()))
            .ReturnsAsync((Bet?)null);
        _selectionRepo.Setup(r => r.GetByIdWithContextAsync(1)).ReturnsAsync(selection);

        var act = () => _sut.PlaceBetAsync(1, request);

        var ex = await Should.ThrowAsync<DomainException>(act);
        ex.Message.ShouldContain("settled or cancelled");
    }

    [Fact]
    public async Task PlaceBet_EventAlreadyStarted_ThrowsDomainException()
    {
        var request = MakeRequest();
        var selection = MakeSelection(startsAt: DateTime.UtcNow.AddHours(-1));

        _betRepo.Setup(r => r.GetByIdempotencyKeyAsync(It.IsAny<string>(), It.IsAny<int>()))
            .ReturnsAsync((Bet?)null);
        _selectionRepo.Setup(r => r.GetByIdWithContextAsync(1)).ReturnsAsync(selection);

        var act = () => _sut.PlaceBetAsync(1, request);

        var ex = await Should.ThrowAsync<DomainException>(act);
        ex.Message.ShouldContain("already started");
    }

    [Fact]
    public async Task PlaceBet_SuspendedMarket_ThrowsDomainException()
    {
        var request = MakeRequest();
        var selection = MakeSelection(marketSuspended: true);

        _betRepo.Setup(r => r.GetByIdempotencyKeyAsync(It.IsAny<string>(), It.IsAny<int>()))
            .ReturnsAsync((Bet?)null);
        _selectionRepo.Setup(r => r.GetByIdWithContextAsync(1)).ReturnsAsync(selection);

        var act = () => _sut.PlaceBetAsync(1, request);

        var ex = await Should.ThrowAsync<DomainException>(act);
        ex.Message.ShouldContain("suspended");
    }

    [Fact]
    public async Task PlaceBet_SelectionNotFound_ThrowsDomainException()
    {
        var request = MakeRequest();

        _betRepo.Setup(r => r.GetByIdempotencyKeyAsync(It.IsAny<string>(), It.IsAny<int>()))
            .ReturnsAsync((Bet?)null);
        _selectionRepo.Setup(r => r.GetByIdWithContextAsync(1))
            .ReturnsAsync((Selection?)null);

        var act = () => _sut.PlaceBetAsync(1, request);

        var ex = await Should.ThrowAsync<DomainException>(act);
        ex.Message.ShouldContain("Selection not found");
    }
}