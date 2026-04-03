namespace BettingApi.Dtos.Response;

public class SelectionResponseDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Odds { get; set; }
    public bool IsWinner { get; set; }
}