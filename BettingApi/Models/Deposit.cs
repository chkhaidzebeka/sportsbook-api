using BettingApi.Models.Enums;

namespace BettingApi.Models;

public class Deposit
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public DepositStatus Status { get; set; } = DepositStatus.Pending;
    public string IdempotencyKey { get; set; } = string.Empty;
    public string ReferenceId { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }

    public int UserAccountId { get; set; }
    public UserAccount UserAccount { get; set; } = null!;
}
