using Impulse_Transact.Enums;

namespace Impulse_Transact.Models;

public class Account
{
    public Guid Id { get; set; }
    public string AccountNumber { get; set; } = null!;
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;

    public decimal Balance { get; set; } = 0;
    public decimal? AccountBalanceLimit { get; set; }
    public decimal TransactionLimit { get; set; } = 1000_000; // Default transaction limit is 1 million
    public string AccountName { get; set; } = null!;

    public CurrencyType Currency { get; set; } = CurrencyType.Naira;
    public AccountType AccountType { get; set; } = AccountType.Savings;
    public AccountStatus Status { get; set; } = AccountStatus.Active;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    
    public ICollection<Transaction> SentTransactions { get; set; } = new List<Transaction>();
    public ICollection<Transaction> ReceivedTransactions { get; set; } = new List<Transaction>();
}