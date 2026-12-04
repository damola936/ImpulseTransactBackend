using Impulse_Transact.Data;
using Impulse_Transact.DTOs;
using Impulse_Transact.Enums;
using Impulse_Transact.Models;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Impulse_Transact.Services;


public class ImpulseTransactService : IImpulseTransactService
{
    private readonly ImpulseTransactContext _dbContext;
    
    public ImpulseTransactService(ImpulseTransactContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Results<CreatedAtRoute<TransactionResponseDto>, Conflict<string>, 
            BadRequest<string>, ProblemHttpResult>>
        StartTransactionAsync(string senderAccountNumber,
        string recipientAccountNumber, decimal amount,
        string? description, string idempotencyKey, IImpulseCurrencyConvert impulseCurrencyConvert,
        CancellationToken cancellationToken)
    {
        var finalDescription = description ?? "No description provided";
        var transactionsQuery = _dbContext.Transactions.AsQueryable();
        var accountsQuery = _dbContext.Accounts.AsQueryable();
        decimal fxAmount = 0;
        Account senderAccount = await accountsQuery.FirstOrDefaultAsync(a =>
            a.AccountNumber == senderAccountNumber);
        Account recipientAccount = await accountsQuery.FirstOrDefaultAsync(a =>
            a.AccountNumber == recipientAccountNumber);
        var senderAccountCurrency = parseCurrencyType(senderAccount.Currency.ToString());
        var recipientAccountCurrency = parseCurrencyType(recipientAccount.Currency.ToString());

        // verify currency is of the available ones
        if(senderAccountCurrency == "Invalid Currency" || recipientAccountCurrency == "Invalid Currency")
        {
            return TypedResults.BadRequest("Invalid Currency");
        }

        // update fxAmount if account is using different currency
        if(senderAccount.Currency != recipientAccount.Currency)
            fxAmount = await impulseCurrencyConvert.Convert(senderAccountCurrency.ToLowerInvariant(),
            recipientAccountCurrency.ToLowerInvariant(), amount, cancellationToken);
        
        // verify sender account exists
        if(senderAccount == null)
            return TypedResults.BadRequest("Sender account does not exist");
        
        // verify recipient account exists
        if(recipientAccount == null)
            return TypedResults.BadRequest("Recipient account does not exist");

        // verify sender and recipient are not the same account
        if(senderAccountNumber == recipientAccountNumber)
            return TypedResults.Conflict("Sender and recipient cannot be the same account");
        
        // verify Amount is greater than 0
        if(amount <= 0)
            return TypedResults.BadRequest("Amount must be greater than 0");
        
        // verify sender has sufficient funds
        if(amount > senderAccount.Balance)
            return TypedResults.BadRequest("Sender does not have sufficient funds");
        
        // verify sender account is active
        if(!(senderAccount.Status == AccountStatus.Active))
            return TypedResults.BadRequest("Sender account is not active");
        
        // verify recipient account is active/can receive money
        if(!(recipientAccount.Status == AccountStatus.Active))
            return TypedResults.BadRequest("Recipient account is not active");
        
        // verify transaction does not exceed transaction limit
        if(amount > senderAccount.TransactionLimit)
            return TypedResults.BadRequest("Transaction exceeds sender's transaction limit");
        
        // verify idempotency key has not already been used
        var existingIdempotency = await _dbContext.IdempotencyRecords
            .Include(r => r.Transaction)
                .ThenInclude(transaction => transaction.SenderAccount)
            .Include(r => r.Transaction)
                .ThenInclude(transaction => transaction.RecipientAccount)
            .FirstOrDefaultAsync(r => r.Key == idempotencyKey, cancellationToken);

        if (existingIdempotency != null)
        {
            return TypedResults.CreatedAtRoute(
                value: new TransactionResponseDto(
                    Id: existingIdempotency.Transaction.Id,
                    SenderAccountId: existingIdempotency.Transaction.SenderAccountId,
                    RecipientAccountId: existingIdempotency.Transaction.RecipientAccountId,
                    SenderAccountNumber: existingIdempotency.Transaction.SenderAccount.AccountNumber,
                    RecipientAccountNumber: existingIdempotency.Transaction.RecipientAccount.AccountNumber,
                    Amount: existingIdempotency.Transaction.Amount,
                    FxAmount: existingIdempotency.Transaction.FxAmount,
                    CreatedAt: existingIdempotency.Transaction.CreatedAt,
                    Status: existingIdempotency.Transaction.Status,
                    Type: existingIdempotency.Transaction.Type,
                    Description: existingIdempotency.Transaction.Description,
                    Reference: existingIdempotency.Transaction.Reference
                    ), routeName: "GetTransactionById", routeValues: new { id = existingIdempotency.Transaction.Id });
        }
        
        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            Transaction virtualTransaction = await StartTransaction(senderAccount, recipientAccount,
                amount, fxAmount, finalDescription, idempotencyKey, cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return TypedResults.CreatedAtRoute(
                value: new TransactionResponseDto(
                    Id: virtualTransaction.Id,
                    SenderAccountId: virtualTransaction.SenderAccountId,
                    RecipientAccountId: virtualTransaction.RecipientAccountId,
                    SenderAccountNumber: senderAccount.AccountNumber,
                    RecipientAccountNumber: recipientAccount.AccountNumber,
                    Amount: virtualTransaction.Amount,
                    FxAmount: virtualTransaction.FxAmount,
                    CreatedAt: virtualTransaction.CreatedAt,
                    Status: virtualTransaction.Status,
                    Type: virtualTransaction.Type,
                    Description: virtualTransaction.Description,
                    Reference: virtualTransaction.Reference
                ), routeName: "GetTransactionById", routeValues: new { id = virtualTransaction.Id });
        }
        catch (Exception exception)
        {
            Console.WriteLine(exception);
            await transaction.RollbackAsync(cancellationToken);
            return TypedResults.Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Internal Server Error",
                detail: "An unexpected error occurred while processing your request.",
                instance: null
            );
        }

    }
    
    private async Task<Transaction> StartTransaction(Account senderAccount,
        Account recipientAccount, decimal amount, decimal? fxAmount, string finalDescription, string idempotencyKey,
        CancellationToken cancellationToken)
    {   
        DateTime transactionDate = DateTime.UtcNow;
        
        // Start / Create a transaction
        Transaction virtualTransaction = new Transaction
        {
            Id = Guid.NewGuid(),
            SenderAccountId = senderAccount.Id,
            SenderAccount = senderAccount,
            RecipientAccountId = recipientAccount.Id,
            RecipientAccount = recipientAccount,
            Amount = amount,
            FxAmount = fxAmount,
            CreatedAt = transactionDate,
            Description = finalDescription,
        };

        // set idempotency key, set transaction status to pending
        string idempKey = idempotencyKey;
        virtualTransaction.Status = TransactionStatus.Pending;
        virtualTransaction.Reference = idempKey + "-" + senderAccount.Id + "-" + recipientAccount.Id;

        // Deduct the amount from the sender account(always same currency)
        senderAccount.Balance -= amount;

        // Add the amount to the recipient account(fx on different currency)
        recipientAccount.Balance += fxAmount ?? amount;
        
        // Create Idempotency Record
        IdempotencyRecord idempotencyRecord = new IdempotencyRecord
        {
            Key = idempKey,
            TransactionId = virtualTransaction.Id,
            CreatedAt = transactionDate,
        };

        // Set transaction status to complete
        virtualTransaction.Status = TransactionStatus.Completed;
        
        // add new items, save changes and return virtual transaction
        _dbContext.Transactions.Add(virtualTransaction);
        _dbContext.Accounts.Update(senderAccount);
        _dbContext.Accounts.Update(recipientAccount);
        _dbContext.IdempotencyRecords.Add(idempotencyRecord);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return virtualTransaction;
    }

    public string parseCurrencyType(string currency)
    {
        var normalizedCurrency = currency.ToLowerInvariant();
        switch (normalizedCurrency)
        {
            case "dollar":
                return "USD";
            case "euro":
                return "EUR";
            case "naira":
                return "NGN";
            case "pound":
                return "GBP";
            case "yen":
                return "JPY";
            default:
                return "Invalid Currency";
        }
    }
}
