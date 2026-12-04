using Impulse_Transact.Enums;

namespace Impulse_Transact.DTOs;

public sealed record CreateAccountRequest(
    string AccountName,
    CurrencyType Currency,
    AccountType AccountType);