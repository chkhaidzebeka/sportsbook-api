using System.ComponentModel.DataAnnotations;

namespace BettingApi.Dtos.Request;

public class CreateMarketRequestDto
{
    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [MinLength(2, ErrorMessage = "Each market must have at least two selections")]
    public List<CreateSelectionRequestDto> Selections { get; set; } = [];
}