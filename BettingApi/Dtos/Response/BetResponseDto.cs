using BettingApi.Models;
using BettingApi.Models.Enums;

namespace BettingApi.Dtos.Response;

public class BetResponseDto
{
    public int Id { get; set; }
    public decimal Stake { get; set; }
    public decimal OddsAtPlacement { get; set; }
    public decimal PotentialWin { get; set; }
    public BetStatus Status { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public int SelectionId { get; set; }
    public string SelectionName { get; set; } = string.Empty;
    public string MarketName { get; set; } = string.Empty;
    public string EventName { get; set; } = string.Empty;
}