using BettingApi.Dtos.Request;
using BettingApi.Dtos.Response;
using BettingApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BettingApi.Controllers.Admin;

[ApiController]
[Route("api/admin/events")]
[Authorize(Roles = "Admin")]
public class AdminEventsController(IEventService eventService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(EventResponseDto), StatusCodes.Status201Created)]
    public async Task<IActionResult> Create([FromBody] CreateEventRequestDto request)
    {
        var ev = await eventService.CreateAsync(request);
        return CreatedAtAction(nameof(EventsController.GetById), "Events", new { id = ev.Id }, ev);
    }
    
    [HttpPost("{id:int}/settle")]
    [ProducesResponseType(typeof(EventResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Settle(int id, [FromBody] SettleEventRequestDto request)
    {
        var ev = await eventService.SettleEventAsync(id, request);
        return Ok(ev);
    }
    
    
    [HttpPost("{id:int}/external-settle")]
    [ProducesResponseType(typeof(EventResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult ExternalSettle(int id, [FromBody] SettleEventRequestDto request)
    {
        return StatusCode(StatusCodes.Status501NotImplemented, new
        {
            message = "External settle is not implemented yet"
        });
    }
    
    [HttpPost("external-sync")]
    public IActionResult ExternalSync()
    {
        return StatusCode(StatusCodes.Status501NotImplemented, new
        {
            message = "External sync is not implemented yet"
        });
    }
}