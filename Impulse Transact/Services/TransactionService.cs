using Impulse_Transact.Data;
using Impulse_Transact.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Impulse_Transact.Services;

public class TransactionService : ITransactionService
{
    private readonly ImpulseTransactContext _dbContext;
    
    public TransactionService(ImpulseTransactContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IEnumerable<TransactionResponseDto>> GetAllTransactionsAsync(string? type,
        string? status, string? search, int page, int pageSize,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.Transactions
            .AsNoTracking()
            .AsQueryable();
        
        if (!string.IsNullOrWhiteSpace(type))
        {
            query = query.Where(transaction => transaction.Type.ToString() == type);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(transaction => transaction.Status.ToString() == status);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(transaction => (transaction.Description != null
                                                && transaction.Description.Contains(search)
                                                || transaction.SenderAccount.AccountNumber.Contains(search)
                                                || transaction.RecipientAccount.AccountNumber.Contains(search)
                                                || transaction.RecipientAccount.AccountName.Contains(search)));
        }

        return await query
            .OrderBy(transaction => transaction.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(transaction => new TransactionResponseDto(
                Id: transaction.Id,
                SenderAccountId: transaction.SenderAccountId,
                RecipientAccountId: transaction.RecipientAccountId,
                SenderAccountNumber: transaction.SenderAccount.AccountNumber,
                RecipientAccountNumber: transaction.RecipientAccount.AccountNumber,
                Amount: transaction.Amount,
                FxAmount: transaction.FxAmount,
                CreatedAt: transaction.CreatedAt,
                Status: transaction.Status,
                Type: transaction.Type,
                Description: transaction.Description,
                Reference: transaction.Reference
            )).ToListAsync(cancellationToken);

    }
}