using BettingApi.Dtos.Response;
using BettingApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BettingApi.Controllers.Admin;

[ApiController]
[Route("api/admin/wallet")]
[Authorize(Roles = "Admin")]
public class AdminWalletController(IWalletService walletService) : ControllerBase
{
    [HttpPost("deposit/{id:int}/approve")]
    [ProducesResponseType(typeof(DepositResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ApproveDeposit(int id)
    {
        var deposit = await walletService.AdminApproveDepositAsync(id);
        return Ok(deposit);
    }
}