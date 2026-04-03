using BettingApi.Models;
using BettingApi.Models.Enums;

namespace BettingApi.Dtos.Response;

public class TransactionResponseDto
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public TransactionType Type { get; set; }
    public string? Reference { get; set; }
    public DateTime CreatedAt { get; set; }
}