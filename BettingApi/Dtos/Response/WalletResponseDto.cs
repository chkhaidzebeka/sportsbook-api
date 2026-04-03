namespace BettingApi.Dtos.Response;

public class WalletResponseDto
{
    public int Id { get; set; }
    public decimal Balance { get; set; }
    public DateTime CreatedAt { get; set; }
}