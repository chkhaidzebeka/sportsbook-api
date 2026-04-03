using System.ComponentModel.DataAnnotations;

namespace BettingApi.Dtos.Request;

public class PlaceBetRequestDto
{
    [Required]
    public int SelectionId { get; set; }

    [Required]
    [Range(0.10, 10000, ErrorMessage = "Stake must be between 0.10 and 10,000")]
    public decimal Stake { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string IdempotencyKey { get; set; } = string.Empty;
}