using BettingApi.Models;
using BettingApi.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BettingApi.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Wallet> Wallets => Set<Wallet>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<Deposit> Deposits => Set<Deposit>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<Market> Markets => Set<Market>();
    public DbSet<Selection> Selections => Set<Selection>();
    public DbSet<Bet> Bets => Set<Bet>();
    
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<Enum>()
            .HaveConversion<string>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        
        var hasher = new PasswordHasher<UserAccount>();

        var admin = new UserAccount { Id = 1, FullName = "Admin User", Username = "admin", Password = "", Role = UserRole.Admin };
        var user  = new UserAccount { Id = 2, FullName = "Regular User", Username = "user",  Password = "", Role = UserRole.User };

        admin.Password = hasher.HashPassword(admin, "admin123");
        user.Password  = hasher.HashPassword(user,  "user123");

        // RefreshToken
        modelBuilder.Entity<RefreshToken>()
            .HasOne(rt => rt.UserAccount)
            .WithMany(ua => ua.RefreshTokens)
            .HasForeignKey(rt => rt.UserAccountId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<RefreshToken>()
            .HasIndex(rt => rt.Token)
            .IsUnique();

        // Wallet
        modelBuilder.Entity<Wallet>()
            .HasOne(w => w.UserAccount)
            .WithOne(ua => ua.Wallet)
            .HasForeignKey<Wallet>(w => w.UserAccountId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Wallet>()
            .Property(w => w.Balance)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Transaction>()
            .Property(t => t.Amount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Deposit>()
            .HasOne(d => d.UserAccount)
            .WithMany(ua => ua.Deposits)
            .HasForeignKey(d => d.UserAccountId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Deposit>()
            .Property(d => d.Amount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Deposit>()
            .HasIndex(d => new { d.IdempotencyKey, d.UserAccountId })
            .IsUnique();
        // Event
        modelBuilder.Entity<Event>()
            .HasMany(e => e.Markets)
            .WithOne(m => m.Event)
            .HasForeignKey(m => m.EventId)
            .OnDelete(DeleteBehavior.Cascade);

        // Market
        modelBuilder.Entity<Market>()
            .HasMany(m => m.Selections)
            .WithOne(s => s.Market)
            .HasForeignKey(s => s.MarketId)
            .OnDelete(DeleteBehavior.Cascade);

        // Selection
        modelBuilder.Entity<Selection>()
            .Property(s => s.Odds)
            .HasPrecision(10, 2);

        // Bet
        modelBuilder.Entity<Bet>()
            .Property(b => b.Stake)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Bet>()
            .Property(b => b.OddsAtPlacement)
            .HasPrecision(10, 2);

        modelBuilder.Entity<Bet>()
            .Property(b => b.PotentialWin)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Bet>()
            .HasIndex(b => b.IdempotencyKey)
            .IsUnique();

        modelBuilder.Entity<Bet>()
            .HasOne(b => b.UserAccount)
            .WithMany(ua => ua.Bets)
            .HasForeignKey(b => b.UserAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Bet>()
            .HasOne(b => b.Selection)
            .WithMany(s => s.Bets)
            .HasForeignKey(b => b.SelectionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}