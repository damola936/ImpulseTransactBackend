using Impulse_Transact.Data;
using Impulse_Transact.DTOs;
using Impulse_Transact.Enums;
using Impulse_Transact.Services;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;

namespace Impulse_Transact.Endpoints;

public static class AccountEndpoints
{
    private const string GetAccountByIdEndpointName = "GetAccountByIdentifier";

    public static void MapAccountEndpoints(this WebApplication app)
    {
        const string baseRoute = "/api/accounts";
        var group = app.MapGroup(baseRoute).WithTags("Accounts").RequireAuthorization();

        #region GET USER ACCOUNT DETAILS BY ACCOUNT NUMBER

        group.MapGet("/{accNo}", async Task<Results<Ok<AccountResponseDto>, ProblemHttpResult>> (
            string accNo, ImpulseTransactContext dbContext, CancellationToken cancellationToken
            ) =>
        {
            var account = await dbContext.Accounts
                .AsNoTracking()
                .Where(account => account.AccountNumber == accNo)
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
                        ),
                    ReceivedTransactions: new List<TransactionResponseDto>(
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
                        )
                    )).FirstOrDefaultAsync(cancellationToken);

            return account is null
                ? TypedResults.Problem(
                    statusCode: 404,
                    title: "Account not found",
                    detail: $"No account with Account Number: {accNo} was found.",
                    instance: $"{baseRoute}/{accNo}")
                : TypedResults.Ok(account);
        }).WithName("GetAccountByAccountNumber")
        .WithSummary("Get account details by Account Number")
        .WithDescription("Returns the details of a single account identified by its Account Number.");

        #endregion

        #region GET ALL ACCOUNTS WITH FILTERS

        group.MapGet("/", async Task<Results<Ok<IEnumerable<AccountResponseDto>>,
                BadRequest<string>>> (ImpulseTransactContext dbContext,
                IAccountService accountService,
                CancellationToken cancellationToken,
                string? type = null, string? currency = null, string? status = null,
                int page = 1, int pageSize = 10) =>
            {
                var dbCount = await dbContext.Accounts.CountAsync(cancellationToken);
                
                // Handling out-of-bounds pagination
                if (page < 1)
                {
                    return TypedResults.BadRequest("Page number must be greater than 0.");
                }

                if (pageSize < 1)
                {
                    return TypedResults.BadRequest("Page size must be greater than 0.");
                }

                if (page > (dbCount + pageSize - 1) / pageSize)
                {
                    return TypedResults.BadRequest("Page number must be less than or equal to the total number of pages.");
                }
                
                // Handling invalid parameters
                if (string.IsNullOrEmpty(type) && string.IsNullOrEmpty(currency) && string.IsNullOrEmpty(status))
                {
                    return TypedResults.BadRequest("At least one filter must be specified.");
                }

                if (type is not null && string.IsNullOrWhiteSpace(type))
                    return TypedResults.BadRequest("Type filter cannot be empty whitespace.");

                if (currency is not null && string.IsNullOrWhiteSpace(currency))
                    return TypedResults.BadRequest("Currency filter cannot be empty whitespace.");

                if (status is not null && string.IsNullOrWhiteSpace(status))
                    return TypedResults.BadRequest("Status filter cannot be empty whitespace.");
                
                if (type is not null && !Enum.IsDefined(typeof(AccountType), type))
                    return TypedResults.BadRequest("Invalid account type.");

                if (status is not null && !Enum.IsDefined(typeof(AccountStatus), status))
                    return TypedResults.BadRequest("Invalid account status.");

                if (currency is not null && !Enum.IsDefined(typeof(CurrencyType), currency))
                    return TypedResults.BadRequest("Invalid currency.");
                
                var accounts = await accountService.GetAllAccountsAsync(
                    type, status, currency, page, pageSize, cancellationToken);

                return TypedResults.Ok(accounts);
            })
            .AddOpenApiOperationTransformer((operation, context, ct) =>
            {
                operation.Summary = "Get all accounts with filters";
                operation.Description = "Returns accounts filtered by type, currency, status, and pagination.";
                
                operation.Parameters.First(p => p.Name == "type").Description =
                    "Optional account type filter, such as Current or Savings.";

                operation.Parameters.First(p => p.Name == "currency").Description =
                    "Optional currency filter, such as Naira or Dollar.";

                operation.Parameters.First(p => p.Name == "status").Description =
                    "Optional account status filter, such as Active or Closed.";

                operation.Parameters.First(p => p.Name == "page").Description =
                    "Page number, starting at 1.";

                operation.Parameters.First(p => p.Name == "pageSize").Description =
                    "Number of accounts returned per page, starting at 10.";

                return Task.CompletedTask;
            });

        #endregion
    }
}