using System.Security.Claims;
using BettingApi.Dtos.Request;
using BettingApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BettingApi.Controllers;

[ApiController]
[Route("api/wallet")]
[Authorize]
public class WalletController(IWalletService walletService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetWallet()
    {
        var userId = GetUserId();
        var wallet = await walletService.GetWalletAsync(userId);
        return Ok(wallet);
    }

    [HttpGet("transactions")]
    public async Task<IActionResult> GetTransactions()
    {
        var userId = GetUserId();
        var transactions = await walletService.GetTransactionsAsync(userId);
        return Ok(transactions);
    }

    [HttpPost("deposit")]
    public async Task<IActionResult> CreateDeposit([FromBody] DepositRequestDto request)
    {
        var userId = GetUserId();
        var deposit = await walletService.CreateDepositAsync(userId, request);
        return CreatedAtAction(nameof(GetDeposits), new { }, deposit);
    }

    [HttpGet("deposits")]
    public async Task<IActionResult> GetDeposits()
    {
        var userId = GetUserId();
        var deposits = await walletService.GetDepositsAsync(userId);
        return Ok(deposits);
    }
    
    private int GetUserId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}