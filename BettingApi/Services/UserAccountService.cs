using BettingApi.Dtos.Request;
using BettingApi.Dtos.Response;
using BettingApi.Models;
using BettingApi.Repositories;
using Microsoft.AspNetCore.Identity;

namespace BettingApi.Services;

public class UserAccountService(
    IUserAccountRepository repository,
    IPasswordHasher<UserAccount> passwordHasher) : IUserAccountService
{
    public async Task<List<UserAccountResponseDto>> GetAllAsync()
        => (await repository.GetAllAsync()).Select(MapToResponseDto).ToList();

    public async Task<UserAccountResponseDto?> GetByIdAsync(int id)
    {
        var user = await repository.GetByIdAsync(id);
        return user is null ? null : MapToResponseDto(user);
    }

    public async Task<UserAccountResponseDto> CreateAsync(CreateUserAccountRequestDto request)
    {
        var user = new UserAccount
        {
            Username = request.Username,
            FullName = request.FullName,
            Password = ""
        };

        user.Password = passwordHasher.HashPassword(user, request.Password);

        user.Wallet = new Wallet();

        await repository.AddAsync(user);
        await repository.SaveChangesAsync();

        return MapToResponseDto(user);
    }

    public async Task<UserAccountResponseDto?> UpdateAsync(int id, UpdateUserAccountRequestDto request)
    {
        var user = await repository.GetByIdAsync(id);
        if (user is null) return null;

        user.FullName = request.FullName ?? user.FullName;
        await repository.SaveChangesAsync();

        return MapToResponseDto(user);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var user = await repository.GetByIdAsync(id);
        if (user is null) return false;

        await repository.DeleteAsync(user);
        await repository.SaveChangesAsync();
        return true;
    }

    private static UserAccountResponseDto MapToResponseDto(UserAccount u) => new()
    {
        Id = u.Id,
        Username = u.Username,
        FullName = u.FullName,
        Role =  u.Role,
    };
}