using BettingApi.Models;
using BettingApi.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BettingApi.Data;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(AppDbContext context)
    {
        await SeedUsersAsync(context);
        await SeedEventsAsync(context);
    }

    private static async Task SeedUsersAsync(AppDbContext context)
    {
        if (await context.UserAccounts.AnyAsync()) return;

        var hasher = new PasswordHasher<UserAccount>();

        var admin = new UserAccount
        {
            FullName = "Admin User",
            Username = "admin",
            Password = "",
            Role = UserRole.Admin,
            Wallet = new Wallet()
        };
        admin.Password = hasher.HashPassword(admin, "admin123");

        var user = new UserAccount
        {
            FullName = "Regular User",
            Username = "user",
            Password = "",
            Role = UserRole.User,
            Wallet = new Wallet { Balance = 500m }
        };
        user.Password = hasher.HashPassword(user, "user123");

        context.UserAccounts.AddRange(admin, user);
        await context.SaveChangesAsync();
    }

    private static async Task SeedEventsAsync(AppDbContext context)
    {
        if (await context.Events.AnyAsync()) return;

        var events = new List<Event>
        {
            new()
            {
                Name = "Chelsea vs Arsenal",
                Sport = "Football",
                StartsAt = DateTime.UtcNow.AddDays(1),
                Status = EventStatus.Upcoming,
                Markets =
                [
                    new Market
                    {
                        Name = "Match Result",
                        Selections =
                        [
                            new Selection { Name = "Chelsea", Odds = 2.10m },
                            new Selection { Name = "Draw",    Odds = 3.40m },
                            new Selection { Name = "Arsenal", Odds = 3.20m }
                        ]
                    },
                    new Market
                    {
                        Name = "Over/Under 2.5 Goals",
                        Selections =
                        [
                            new Selection { Name = "Over 2.5",  Odds = 1.85m },
                            new Selection { Name = "Under 2.5", Odds = 1.95m }
                        ]
                    }
                ]
            },
            new()
            {
                Name = "Lakers vs Bulls",
                Sport = "Basketball",
                StartsAt = DateTime.UtcNow.AddDays(2),
                Status = EventStatus.Upcoming,
                Markets =
                [
                    new Market
                    {
                        Name = "Match Winner",
                        Selections =
                        [
                            new Selection { Name = "Lakers", Odds = 1.75m },
                            new Selection { Name = "Bulls",  Odds = 2.10m }
                        ]
                    }
                ]
            },
            new()
            {
                Name = "Djokovic vs Alcaraz",
                Sport = "Tennis",
                StartsAt = DateTime.UtcNow.AddDays(3),
                Status = EventStatus.Upcoming,
                Markets =
                [
                    new Market
                    {
                        Name = "Match Winner",
                        Selections =
                        [
                            new Selection { Name = "Djokovic", Odds = 2.20m },
                            new Selection { Name = "Alcaraz",  Odds = 1.65m }
                        ]
                    }
                ]
            }
        };

        context.Events.AddRange(events);
        await context.SaveChangesAsync();
    }
}