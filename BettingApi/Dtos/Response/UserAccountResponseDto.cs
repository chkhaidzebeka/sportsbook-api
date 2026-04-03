using BettingApi.Models;
using BettingApi.Models.Enums;

namespace BettingApi.Dtos.Response
{
    public class UserAccountResponseDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = String.Empty;
        public string Username { get; set; } = String.Empty;
        public UserRole Role { get; set; } = UserRole.User;
    }
}
