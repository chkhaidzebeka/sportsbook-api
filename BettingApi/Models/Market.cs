namespace BettingApi.Models;

public class Market
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;   // "Match Result", "Over/Under 2.5"
    public bool IsSuspended { get; set; } = false;

    public int EventId { get; set; }
    public Event Event { get; set; } = null!;

    public ICollection<Selection> Selections { get; set; } = new List<Selection>();
}