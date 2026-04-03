using BettingApi.Dtos.Request;
using BettingApi.Dtos.Response;

namespace BettingApi.Services;

public interface IBetService
{
    Task<BetResponseDto> PlaceBetAsync(int userId, PlaceBetRequestDto request);
    Task<List<BetResponseDto>> GetUserBetsAsync(int userId);
    Task<BetResponseDto> GetByIdAsync(int userId, int betId);
}