namespace BettingApi.Models;

public class Selection
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;   // "Chelsea", "Draw", "Over 2.5"
    public decimal Odds { get; set; }                  // e.g. 2.50
    public bool IsWinner { get; set; } = false;        // set during settlement

    public int MarketId { get; set; }
    public Market Market { get; set; } = null!;

    public ICollection<Bet> Bets { get; set; } = new List<Bet>();
}