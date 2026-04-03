using BettingApi.Dtos.Request;
using BettingApi.Dtos.Response;
using BettingApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BettingApi.Controllers;

[Route("api/[controller]")]
[ApiController]
public class AuthController(IAuthService authService,
    IUserAccountService userAccountService) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType(typeof(LoginResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequestDto request)
    {
        var result = await authService.LoginAsync(request);

        if (result.IsFailure)
            return StatusCode(result.StatusCode, new ErrorResponseDto { Message = result.Error! });

        return Ok(result.Value);
    }
    
    [AllowAnonymous]
    [HttpPost("register")]
    [ProducesResponseType(typeof(UserAccountResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Register([FromBody] CreateUserAccountRequestDto request)
    {
        var user = await userAccountService.CreateAsync(request);
        return CreatedAtAction(nameof(GetCurrentUser), null, user);
    }

    [AllowAnonymous]
    [HttpPost("refresh")]
    [ProducesResponseType(typeof(LoginResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequestDto refreshTokenRequest)
    {
        var result = await authService.RefreshTokenAsync(refreshTokenRequest);

        if (result.IsFailure)
            return StatusCode(result.StatusCode, new ErrorResponseDto { Message = result.Error! });

        return Ok(result.Value);
    }
    
    [Authorize]
    [HttpDelete("revoke")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErrorResponseDto), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Revoke([FromBody] RevokeTokenRequestDto request)
    {
        var success = await authService.RevokeRefreshTokenAsync(request.RefreshToken);

        if (!success)
            return BadRequest(new ErrorResponseDto { Message = "Invalid refresh token" });

        return Ok();
    }
    
    [Authorize]
    [HttpGet("me")]
    [ProducesResponseType(typeof(UserAccountResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetCurrentUser()
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (userId == null)
            return Unauthorized(new ErrorResponseDto { Message = "Invalid token" });

        var user = await userAccountService.GetByIdAsync(int.Parse(userId));
        if (user == null)
            return NotFound();

        return Ok(user);
    }

    [Authorize]
    [HttpDelete("revoke-all")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> RevokeAll()
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        if (userId == null)
            return Unauthorized(new ErrorResponseDto { Message = "Invalid token" });

        var revokedCount = await authService.RevokeAllUserTokensAsync(int.Parse(userId));

        return Ok(new { RevokedTokens = revokedCount });
    }
}
