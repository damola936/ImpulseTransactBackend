using Impulse_Transact.Enums;

namespace Impulse_Transact.DTOs;

public sealed record TransactionResponseDto(
    Guid Id,
    Guid SenderAccountId,
    Guid RecipientAccountId,
    string SenderAccountNumber,
    string RecipientAccountNumber,
    decimal Amount,
    decimal? FxAmount,
    DateTimeOffset CreatedAt,
    TransactionStatus Status,
    TransactionType Type,
    string? Description,
    string? Reference
    );