using System.ComponentModel.DataAnnotations;

namespace BettingApi.Dtos.Request
{
    public class RefreshTokenRequestDto
    {
        [Required]
        public string AccessToken { get; set; } = string.Empty;
        [Required]
        public string RefreshToken { get; set; } = string.Empty;
    }
}
