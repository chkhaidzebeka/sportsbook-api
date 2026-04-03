using System.ComponentModel.DataAnnotations;

namespace BettingApi.Dtos.Request;

public class SettleEventRequestDto
{
    [Required]
    [MinLength(1, ErrorMessage = "At least one winning selection must be provided")]
    public List<int> WinningSelectionIds { get; set; } = [];
}