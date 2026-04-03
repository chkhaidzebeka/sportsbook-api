using BettingApi.Models;
using BettingApi.Models.Enums;

namespace BettingApi.Dtos.Response;

public class EventResponseDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Sport { get; set; } = string.Empty;
    public DateTime StartsAt { get; set; }
    public EventStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<MarketResponseDto> Markets { get; set; } = [];
}