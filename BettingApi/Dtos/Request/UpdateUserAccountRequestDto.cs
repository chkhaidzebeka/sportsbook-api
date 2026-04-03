using System.ComponentModel.DataAnnotations;

namespace BettingApi.Dtos.Request
{
    public class UpdateUserAccountRequestDto
    {
        [Required]
        public string FullName { get; set; } = String.Empty;
    }
}
