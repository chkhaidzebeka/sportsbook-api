namespace BettingApi.Models;

public class Wallet
{
    public int Id { get; set; }
    public decimal Balance { get; set; } = 0;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public int UserAccountId { get; set; }
    public UserAccount UserAccount { get; set; } = null!;

    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
}