using System.ComponentModel.DataAnnotations;

namespace BettingApi.Dtos.Request
{
    public class LoginRequestDto
    {
        [Required]
        public string Username { get; set; } = String.Empty;
        [Required]
        public string Password { get; set; } = String.Empty;
    }
}