using BettingApi.Models.Enums;

namespace BettingApi.Models;

public class Bet
{
    public int Id { get; set; }
    public decimal Stake { get; set; }
    public decimal OddsAtPlacement { get; set; }
    public decimal PotentialWin { get; set; }
    public BetStatus Status { get; set; } = BetStatus.Pending;
    public string IdempotencyKey { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int UserAccountId { get; set; }
    public UserAccount UserAccount { get; set; } = null!;

    public int SelectionId { get; set; }
    public Selection Selection { get; set; } = null!;
}