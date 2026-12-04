using Impulse_Transact.Enums;

namespace Impulse_Transact.DTOs;

public sealed record AccountWithTransactionsResponseDto(
    Guid Id,
    string AccountNumber,
    decimal Balance,
    decimal? AccountBalanceLimit,
    decimal TransactionLimit,
    string AccountName,
    CurrencyType Currency,
    AccountType AccountType,
    AccountStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    List<TransactionResponseDto> Transactions
);