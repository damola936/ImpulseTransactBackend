using Impulse_Transact.Data;
using Impulse_Transact.DTOs;
using Impulse_Transact.Enums;
using Impulse_Transact.Services;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Impulse_Transact.Endpoints;

public static class TransactionEndpoints
{
    private const string GetTransactionByIdEndpointName = "GetTransactionById";

    public static void MapTransactionEndpoints(this WebApplication app)
    {
        const string baseRoute = "/api/transactions";
        var group = app.MapGroup(baseRoute).WithTags("Transactions").RequireAuthorization();

        #region GET TRANSACTION DETAILS BY ID

        group.MapGet("/{id:guid}", async Task<Results<Ok<TransactionResponseDto>, ProblemHttpResult>> (
            Guid id, ImpulseTransactContext dbContext, CancellationToken cancellationToken
            ) =>
        {
            var transaction = await dbContext.Transactions
                .AsNoTracking()
                .Where(transaction => transaction.Id == id)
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
                    )).FirstOrDefaultAsync(cancellationToken);

            return transaction is null
                ? TypedResults.Problem(
                    statusCode: 404,
                    title: "Transaction not found",
                    detail: $"No transaction with ID: {id} was found.",
                    instance: $"{baseRoute}/{id}")
                : TypedResults.Ok(transaction);
        }).WithName(GetTransactionByIdEndpointName).WithSummary("Get transaction details by ID")
        .WithDescription("Returns the details of a single transaction identified by its ID.");

        #endregion

        #region GET ALL TRANSACTIONS WITH FILTERS

        group.MapGet("/", async Task<Results<Ok<IEnumerable<TransactionResponseDto>>,
            BadRequest<string>>> (ImpulseTransactContext dbContext, ITransactionService transactionService,
            CancellationToken cancellationToken, int page = 1,
            int pageSize = 20, string? type = null, string? status = null, string? search = null) =>
        {
            type = string.IsNullOrWhiteSpace(type) ? null : type;
            status = string.IsNullOrWhiteSpace(status) ? null : status;
            search = string.IsNullOrWhiteSpace(search) ? null : search;

            var dbCount = await dbContext.Transactions.CountAsync(cancellationToken);
            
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
                
            if (type is not null && !Enum.IsDefined(typeof(TransactionType), type))
                return TypedResults.BadRequest("Invalid account type.");

            if (status is not null && !Enum.IsDefined(typeof(TransactionStatus), status))
                return TypedResults.BadRequest("Invalid account status.");
            
            // GET TRANSACTIONS
            var transactions = await transactionService.GetAllTransactionsAsync(
                type,
                status,
                search, page, pageSize,
                cancellationToken);
            
            return TypedResults.Ok(transactions);
        })
        .AddOpenApiOperationTransformer((operation, context, ct) =>
        {
            operation.Summary = "Get all transactions with filters";
            operation.Description = "Returns transactions filtered by type, status, search term, and pagination.";
                
            operation.Parameters.First(p => p.Name == "type").Description =
                "Optional transaction type filter, such as Transfer or Withdrawal.";

            operation.Parameters.First(p => p.Name == "search").Description =
                "Optional search term filter, such as a transaction ID or description.";

            operation.Parameters.First(p => p.Name == "status").Description =
                "Optional transaction status filter, such as Pending or Completed.";

            operation.Parameters.First(p => p.Name == "page").Description =
                "Page number, starting at 1.";

            operation.Parameters.First(p => p.Name == "pageSize").Description =
                "Number of transactions returned per page, starting at 20.";

            return Task.CompletedTask;
        });

        #endregion

        #region START/CREATE A TRANSACTION BETWEEN TWO ACCOUNTS
        // Standard is one header (idempotency key) + one JSON body (the transfer details)
        group.MapPost("/", async Task<Results<CreatedAtRoute<TransactionResponseDto>,
            Conflict<string>, BadRequest<string>, ProblemHttpResult>>(
            IImpulseTransactService transactService,
            IImpulseCurrencyConvert impulseCurrencyConvert,
            CancellationToken cancellationToken,
            [FromBody] CreateTransactionRequest request,
            [FromHeader(Name = "Idempotency-Key")] string idempotencyKey) =>
        {
            if (string.IsNullOrWhiteSpace(request.SenderAccountNumber))
            {
                return TypedResults.BadRequest("Sender account number cannot be empty.");
            }

            if (string.IsNullOrWhiteSpace(request.RecipientAccountNumber))
            {
                return TypedResults.BadRequest("Recipient account number cannot be empty.");
            }

            if (request.Description is not null && string.IsNullOrWhiteSpace(request.Description))
            {
                return TypedResults.BadRequest("Description cannot be empty whitespace.");
            }
            
            return await transactService.StartTransactionAsync(request.SenderAccountNumber,
                request.RecipientAccountNumber, request.Amount, request.Description,
                idempotencyKey, impulseCurrencyConvert, cancellationToken);
        }).WithSummary("Initiate a transaction between two accounts. With Idempotency-Key header.").WithDescription(
            "Initiate a transaction between two accounts. With Idempotency-Key header. " +
            "The Idempotency-Key header is used to prevent duplicate transactions from being created if the request is sent multiple times."
            );

        #endregion
    }
}