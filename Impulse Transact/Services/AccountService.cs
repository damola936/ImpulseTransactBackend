using Impulse_Transact.Data;
using Impulse_Transact.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Impulse_Transact.Services;

public class AccountService : IAccountService
{
    private readonly ImpulseTransactContext _dbContext;
    
    public AccountService(ImpulseTransactContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IEnumerable<AccountResponseDto>> GetAllAccountsAsync(string? type, string? status,
        string? currency, int page, int pageSize,
        CancellationToken cancellationToken)
    {
        var query = _dbContext.Accounts
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(type))
        {
            query = query.Where(account => account.AccountType.ToString() == type);
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            query = query.Where(account => account.Status.ToString() == status);
        }

        if (!string.IsNullOrWhiteSpace(currency))
        {
            query = query.Where(account => account.Currency.ToString() == currency);
        }

        return await query
            .OrderBy(account => account.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(account => new AccountResponseDto(
                Id: account.Id,
                AccountNumber: account.AccountNumber,
                Balance: account.Balance,
                AccountBalanceLimit: account.AccountBalanceLimit,
                TransactionLimit: account.TransactionLimit,
                AccountName: account.AccountName,
                Currency: account.Currency,
                AccountType: account.AccountType,
                Status: account.Status,
                CreatedAt: account.CreatedAt,
                UpdatedAt: account.UpdatedAt,
                SentTransactions: new List<TransactionResponseDto>(
                    account.SentTransactions.Select(transaction => new TransactionResponseDto(
                        Id: transaction.Id,
                        SenderAccountId: transaction.SenderAccountId,
                        RecipientAccountId: transaction.RecipientAccountId,
                        SenderAccountNumber: transaction.SenderAccount.AccountNumber,
                        RecipientAccountNumber: transaction.RecipientAccount.AccountNumber,
                        Amount: transaction.Amount,
                        FxAmount: transaction.FxAmount,
                        CreatedAt: transaction.CreatedAt,
                        Status: transaction.Status,
                        Type : transaction.Type,
                        Description: transaction.Description,
                        Reference: transaction.Reference
                    ))    
                ),
                ReceivedTransactions: new List<TransactionResponseDto>(
                    account.ReceivedTransactions.Select(transaction => new TransactionResponseDto(
                        Id: transaction.Id,
                        SenderAccountId: transaction.SenderAccountId,
                        RecipientAccountId: transaction.RecipientAccountId,
                        SenderAccountNumber: transaction.SenderAccount.AccountNumber,
                        RecipientAccountNumber: transaction.RecipientAccount.AccountNumber,
                        Amount: transaction.Amount,
                        FxAmount: transaction.FxAmount,
                        CreatedAt: transaction.CreatedAt,
                        Status: transaction.Status,
                        Type : transaction.Type,
                        Description: transaction.Description,
                        Reference: transaction.Reference
                    ))
                )))
            .ToListAsync(cancellationToken);
    }
}