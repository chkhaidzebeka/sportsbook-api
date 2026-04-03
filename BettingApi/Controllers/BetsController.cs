using System.Security.Claims;
using BettingApi.Dtos.Request;
using BettingApi.Dtos.Response;
using BettingApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BettingApi.Controllers;

[ApiController]
[Route("api/bets")]
[Authorize]
public class BetsController(IBetService betService) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(BetResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> PlaceBet([FromBody] PlaceBetRequestDto request)
    {
        var userId = GetUserId();
        var bet = await betService.PlaceBetAsync(userId, request);
        return CreatedAtAction(nameof(GetById), new { id = bet.Id }, bet);
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<BetResponseDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUserBets()
    {
        var userId = GetUserId();
        var bets = await betService.GetUserBetsAsync(userId);
        return Ok(bets);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(BetResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var userId = GetUserId();
        var bet = await betService.GetByIdAsync(userId, id);
        return Ok(bet);
    }

    private int GetUserId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}