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

public class WalletServiceTests
{
    private readonly Mock<IWalletRepository> _walletRepo = new();
    private readonly Mock<IDepositRepository> _depositRepo = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly WalletService _sut;

    public WalletServiceTests()
    {
        _unitOfWork.Setup(u => u.BeginTransactionAsync()).Returns(Task.CompletedTask);
        _unitOfWork.Setup(u => u.CommitAsync()).Returns(Task.CompletedTask);
        _unitOfWork.Setup(u => u.RollbackAsync()).Returns(Task.CompletedTask);

        _sut = new WalletService(
            _walletRepo.Object,
            _depositRepo.Object,
            _unitOfWork.Object);
    }

    private static Wallet MakeWallet(decimal balance = 200m) => new()
    {
        Id = 1,
        UserAccountId = 1,
        Balance = balance,
        Transactions = []
    };

    private static DepositRequestDto MakeDepositRequest(decimal amount = 100m) => new()
    {
        Amount = amount,
        IdempotencyKey = Guid.NewGuid().ToString()
    };

    [Fact]
    public async Task AdminApproveDeposit_WhenTransactionFails_ShouldNotCompleteDeposit()
    {
        
        var deposit = new Deposit
        {
            Id = 1,
            Amount = 200m,
            Status = DepositStatus.Pending,
            UserAccountId = 1,
            ReferenceId = "PAY-TEST"
        };

        var wallet = MakeWallet();

        _depositRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(deposit);
        _walletRepo.Setup(r => r.GetByUserIdAsync(1)).ReturnsAsync(wallet);

        _walletRepo.Setup(r => r.CreditBalanceAsync(wallet.Id, deposit.Amount))
            .ThrowsAsync(new Exception("DB failure"));

        var act = () => _sut.AdminApproveDepositAsync(1);

        
        await Should.ThrowAsync<Exception>(act);

        deposit.Status.ShouldBe(DepositStatus.Pending);
        deposit.CompletedAt.ShouldBeNull();

        _walletRepo.Verify(r => r.AddTransactionAsync(It.IsAny<Transaction>()), Times.Never);
    }

    [Fact]
    public async Task GetWallet_WalletExists_ReturnsDto()
    {
        _walletRepo.Setup(r => r.GetByUserIdAsync(1))
            .ReturnsAsync(MakeWallet(300m));

        var result = await _sut.GetWalletAsync(1);

        result.Balance.ShouldBe(300m);
    }

    [Fact]
    public async Task GetWallet_WalletNotFound_ThrowsDomainException()
    {
        _walletRepo.Setup(r => r.GetByUserIdAsync(1))
            .ReturnsAsync((Wallet?)null);

        var act = () => _sut.GetWalletAsync(1);

        var ex = await Should.ThrowAsync<DomainException>(act);
        ex.Message.ShouldContain("Wallet not found");
    }


    [Fact]
    public async Task CreateDeposit_ValidAmount_CreatesDeposit()
    {
        var request = MakeDepositRequest(250m);

        _depositRepo.Setup(r => r.GetByIdempotencyKeyAsync(request.IdempotencyKey, 1))
            .ReturnsAsync((Deposit?)null);

        Deposit? saved = null;
        _depositRepo.Setup(r => r.AddAsync(It.IsAny<Deposit>()))
            .Callback<Deposit>(d => saved = d)
            .Returns(Task.CompletedTask);

        var result = await _sut.CreateDepositAsync(1, request);

        saved.ShouldNotBeNull();
        saved!.Amount.ShouldBe(250m);
        saved.Status.ShouldBe(DepositStatus.Pending);
        saved.UserAccountId.ShouldBe(1);

        result.Status.ShouldBe(DepositStatus.Pending);
    }

    [Fact]
    public async Task CreateDeposit_SameIdempotencyKey_ReturnsSameDeposit()
    {
        var request = MakeDepositRequest();
        var existing = new Deposit
        {
            Id = 5,
            Amount = request.Amount,
            Status = DepositStatus.Pending,
            IdempotencyKey = request.IdempotencyKey,
            UserAccountId = 1,
            ReferenceId = "PAY-EXISTING"
        };

        _depositRepo.Setup(r => r.GetByIdempotencyKeyAsync(request.IdempotencyKey, 1))
            .ReturnsAsync(existing);

        var result = await _sut.CreateDepositAsync(1, request);

        result.Id.ShouldBe(5);
        _depositRepo.Verify(r => r.AddAsync(It.IsAny<Deposit>()), Times.Never);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-50)]
    [InlineData(10001)]
    public async Task CreateDeposit_InvalidAmount_ThrowsDomainException(decimal amount)
    {
        var request = MakeDepositRequest(amount);

        _depositRepo.Setup(r => r.GetByIdempotencyKeyAsync(It.IsAny<string>(), It.IsAny<int>()))
            .ReturnsAsync((Deposit?)null);

        var act = () => _sut.CreateDepositAsync(1, request);

        await Should.ThrowAsync<DomainException>(act);
    }


    [Fact]
    public async Task AdminApproveDeposit_PendingDeposit_CompletesAndCreditsWallet()
    {
        var deposit = new Deposit
        {
            Id = 1,
            Amount = 200m,
            Status = DepositStatus.Pending,
            UserAccountId = 1,
            ReferenceId = "PAY-TEST"
        };
        var wallet = MakeWallet();

        _depositRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(deposit);
        _walletRepo.Setup(r => r.GetByUserIdAsync(1)).ReturnsAsync(wallet);

        var result = await _sut.AdminApproveDepositAsync(1);

        result.Status.ShouldBe(DepositStatus.Completed);
        result.CompletedAt.ShouldNotBeNull();

        _walletRepo.Verify(r => r.CreditBalanceAsync(wallet.Id, 200m), Times.Once);
        _walletRepo.Verify(r => r.AddTransactionAsync(It.Is<Transaction>(t =>
            t.Type == TransactionType.Deposit &&
            t.Amount == 200m)), Times.Once);
    }

    [Fact]
    public async Task AdminApproveDeposit_AlreadyCompleted_ThrowsDomainException()
    {
        var deposit = new Deposit
        {
            Id = 1,
            Amount = 100m,
            Status = DepositStatus.Completed,
            UserAccountId = 1,
            ReferenceId = "PAY-TEST"
        };

        _depositRepo.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(deposit);

        var act = () => _sut.AdminApproveDepositAsync(1);

        var ex = await Should.ThrowAsync<DomainException>(act);
        ex.Message.ShouldContain("already completed");
    }

    [Fact]
    public async Task AdminApproveDeposit_NotFound_ThrowsDomainException()
    {
        _depositRepo.Setup(r => r.GetByIdAsync(99)).ReturnsAsync((Deposit?)null);

        var act = () => _sut.AdminApproveDepositAsync(99);

        var ex = await Should.ThrowAsync<DomainException>(act);
        ex.Message.ShouldContain("not found");
    }
}