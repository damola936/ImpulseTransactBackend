using Impulse_Transact.DTOs;

namespace Impulse_Transact.Services;

public interface ITransactionService
{
    Task<IEnumerable<TransactionResponseDto>> GetAllTransactionsAsync(
        string? type,
        string? status,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken);
}