using System.ComponentModel.DataAnnotations;

namespace BettingApi.Dtos.Request;

public class CreateSelectionRequestDto
{
    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    [Range(1.01, 1000, ErrorMessage = "Odds must be greater than 1")]
    public decimal Odds { get; set; }
}