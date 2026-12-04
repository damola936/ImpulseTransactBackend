using Impulse_Transact.Models;
using Microsoft.EntityFrameworkCore;

namespace Impulse_Transact.Data;

public class ImpulseTransactContext(
    DbContextOptions<ImpulseTransactContext> options
) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Account> Accounts => Set<Account>();
    
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<StoredFile> Files => Set<StoredFile>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // USER
        modelBuilder.Entity<User>().Property(user => user.UserType).HasConversion<string>();
        modelBuilder.Entity<User>().HasIndex(user => user.Email).IsUnique();
        modelBuilder.Entity<User>().HasMany(user =>
        user.RefreshTokens).WithOne(token => token.User).HasForeignKey(token => token.UserId);
        
        // ACCOUNT
        modelBuilder.Entity<Account>().HasIndex(account => account.AccountNumber).IsUnique();
        modelBuilder.Entity<Account>().HasOne(account
            => account.User).WithMany(user => user.Accounts).HasForeignKey(account => account.UserId);
        modelBuilder.Entity<Account>().Property(account => account.AccountType).HasConversion<string>();
        modelBuilder.Entity<Account>().Property(account => account.Status).HasConversion<string>();
        modelBuilder.Entity<Account>().Property(account => account.Currency).HasConversion<string>();
        modelBuilder.Entity<Account>().Property(account => account.Balance).HasPrecision(18, 2);
        
        // TRANSACTION
        modelBuilder.Entity<Transaction>()
            .HasOne(transaction => transaction.SenderAccount)
            .WithMany(account => account.SentTransactions)
            .HasForeignKey(transaction => transaction.SenderAccountId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Transaction>()
            .HasOne(transaction => transaction.RecipientAccount)
            .WithMany(account => account.ReceivedTransactions)
            .HasForeignKey(transaction => transaction.RecipientAccountId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Transaction>().Property(transaction => transaction.Type).HasConversion<string>();
        modelBuilder.Entity<Transaction>().Property(transaction => transaction.Status).HasConversion<string>();
        modelBuilder.Entity<Transaction>()
            .HasOne(transaction => transaction.IdempotencyRecord)
            .WithOne(record => record.Transaction).
            HasForeignKey<IdempotencyRecord>(record => record.TransactionId);
        
        // IDEMPOTENCY RECORD
        modelBuilder.Entity<IdempotencyRecord>().HasIndex(record => record.Key).IsUnique();

        // REFRESH TOKEN
        modelBuilder.Entity<RefreshToken>().HasIndex(token => token.Id).IsUnique();

        // STORED FILE
        modelBuilder.Entity<StoredFile>().HasOne(file => file.User).WithMany(user => user.StoredFiles).HasForeignKey(file => file.UserId);
    }
}