using System.ComponentModel.DataAnnotations;

namespace BettingApi.Dtos.Request;

public class DepositRequestDto
{
    [Required]
    [Range(1, 10000, ErrorMessage = "Deposit amount must be between 1 and 10,000")]
    public decimal Amount { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string IdempotencyKey { get; set; } = string.Empty;
}