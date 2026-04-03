using BettingApi.Models.Enums;

namespace BettingApi.Models;

public class UserAccount
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.User;

    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
    public Wallet? Wallet { get; set; }
    public ICollection<Bet> Bets { get; set; } = new List<Bet>();
    public ICollection<Deposit> Deposits { get; set; } = new List<Deposit>();
}