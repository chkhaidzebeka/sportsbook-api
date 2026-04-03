using BettingApi.Dtos.Request;
using BettingApi.Dtos.Response;

namespace BettingApi.Services
{
    public interface IUserAccountService
    {
        Task<List<UserAccountResponseDto>> GetAllAsync();
        Task<UserAccountResponseDto?> GetByIdAsync(int id);
        Task<UserAccountResponseDto> CreateAsync(CreateUserAccountRequestDto request);
        Task<UserAccountResponseDto?> UpdateAsync(int id, UpdateUserAccountRequestDto request);
        Task<bool> DeleteAsync(int id);
    }
}