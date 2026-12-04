using Impulse_Transact.DTOs;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Impulse_Transact.Services;

public interface IImpulseTransactService
{
    Task<Results<CreatedAtRoute<TransactionResponseDto>, Conflict<string>,
     BadRequest<string>, ProblemHttpResult>>
        StartTransactionAsync(
        string senderAccountNumber,
        string recipientAccountNumber,
        decimal amount,
        string? description,
        string idempotencyKey,
        IImpulseCurrencyConvert impulseCurrencyConvert,
        CancellationToken cancellationToken);
}