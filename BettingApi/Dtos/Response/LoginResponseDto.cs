namespace BettingApi.Dtos.Response
{
    public class LoginResponseDto
    {
        public string Username { get; set; } = String.Empty;
        public string AccessToken { get; set; } = String.Empty;
        public string RefreshToken { get; set; } = String.Empty;
        public int ExpiresIn { get; set; }
    }
}