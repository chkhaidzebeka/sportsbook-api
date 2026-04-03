using System.ComponentModel.DataAnnotations;

namespace BettingApi.Dtos.Request;

public class CreateEventRequestDto
{
    [Required]
    [StringLength(200, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 2)]
    public string Sport { get; set; } = string.Empty;

    [Required]
    public DateTime StartsAt { get; set; }

    [Required]
    [MinLength(1, ErrorMessage = "At least one market is required")]
    public List<CreateMarketRequestDto> Markets { get; set; } = [];
}