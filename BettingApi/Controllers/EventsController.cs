using BettingApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BettingApi.Controllers;

[ApiController]
[Route("api/events")]
[Authorize]
public class EventsController(IEventService eventService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetActive()
    {
        var events = await eventService.GetActiveEventsAsync();
        return Ok(events);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var ev = await eventService.GetByIdAsync(id);
        return Ok(ev);
    }
}