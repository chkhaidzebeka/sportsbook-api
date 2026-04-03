using BettingApi.Dtos.Request;
using BettingApi.Dtos.Response;

namespace BettingApi.Services;

public interface IEventService
{
    Task<EventResponseDto> CreateAsync(CreateEventRequestDto request);
    Task<List<EventResponseDto>> GetActiveEventsAsync();
    Task<EventResponseDto> GetByIdAsync(int id);
    Task<EventResponseDto> SettleEventAsync(int eventId, SettleEventRequestDto request);
}