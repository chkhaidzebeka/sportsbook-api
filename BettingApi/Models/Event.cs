using BettingApi.Models.Enums;

namespace BettingApi.Models;

public class Event
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;      // "Chelsea vs Arsenal"
    public string Sport { get; set; } = string.Empty;     // "Football"
    public DateTime StartsAt { get; set; }
    public EventStatus Status { get; set; } = EventStatus.Upcoming;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Market> Markets { get; set; } = new List<Market>();
}