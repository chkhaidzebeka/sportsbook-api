namespace BettingApi.Dtos.Response;

public class MarketResponseDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsSuspended { get; set; }
    public List<SelectionResponseDto> Selections { get; set; } = [];
}