namespace BettingApi.Dtos.Request;

public class RevokeTokenRequestDto
{
    public string RefreshToken { get; set; } = null!;
}