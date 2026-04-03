using BettingApi.Dtos.Request;
using BettingApi.Dtos.Response;

namespace BettingApi.Services;

public interface IWalletService
{
    Task<WalletResponseDto> GetWalletAsync(int userId);
    Task<List<TransactionResponseDto>> GetTransactionsAsync(int userId);
    Task<DepositResponseDto> CreateDepositAsync(int userId, DepositRequestDto request);
    Task<List<DepositResponseDto>> GetDepositsAsync(int userId);
    Task<DepositResponseDto> AdminApproveDepositAsync(int depositId);
}