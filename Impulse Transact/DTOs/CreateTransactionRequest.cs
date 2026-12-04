using System.ComponentModel;
using Impulse_Transact.Enums;

namespace Impulse_Transact.DTOs;

public sealed record CreateTransactionRequest(
    [property: Description("Account number the funds are debited from.")] string SenderAccountNumber,
    [property: Description("Account number the funds are credited to.")] string RecipientAccountNumber,
    [property: Description("Transfer amount in the account's currency.")] decimal Amount,
    [property: Description("Optional free-text memo for the transfer.")] string? Description = null);