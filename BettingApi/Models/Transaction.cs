using BettingApi.Models.Enums;

namespace BettingApi.Models;

public class Transaction
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public TransactionType Type { get; set; }
    public string? Reference { get; set; }  // example: BetId
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int WalletId { get; set; }
    public Wallet Wallet { get; set; } = null!;
}