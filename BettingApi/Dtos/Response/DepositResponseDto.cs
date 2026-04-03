using BettingApi.Models;
using BettingApi.Models.Enums;

namespace BettingApi.Dtos.Response;

public class DepositResponseDto
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public DepositStatus Status { get; set; }
    public string ReferenceId { get; set; } = string.Empty;
    public string IdempotencyKey { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}