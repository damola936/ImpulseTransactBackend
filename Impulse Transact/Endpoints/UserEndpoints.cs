using Impulse_Transact.Data;
using Impulse_Transact.DTOs;
using Impulse_Transact.Models;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Impulse_Transact.Services;

namespace Impulse_Transact.Endpoints;

public static class UserEndpoints
{
    private const string GetUserByEmailEndpointName = "GetUserByEmail";

    public static void MapUserEndpoints(this WebApplication app)
    {
        const string baseRoute = "/api/users";
        var group = app.MapGroup(baseRoute).WithTags("Users").RequireAuthorization();

        #region GET USER

        group.MapGet("/", async Task<Results<Ok<List<UserDto>>,
            BadRequest<string>>> (ImpulseTransactContext dbContext, CancellationToken cancellationToken, int page = 1,
            int pageSize = 10) =>
        {
            var dbCount = await dbContext.Users.CountAsync(cancellationToken);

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

            var userDtos = await dbContext.Users
                .AsNoTracking()
                .OrderBy(user => user.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(user => new UserDto(
                    user.Id,
                    user.Email,
                    user.FirstName,
                    user.LastName,
                    user.CreatedAt,
                    user.ImageUrl,
                    Image: user.StoredFiles
                        .OrderByDescending(file => file.Id)
                        .Select(file => new StoredFileResponseDto(
                            file.Id, file.FileName, file.ContentType, file.UploadedAt))
                        .FirstOrDefault(),
                    user.UserType,
                    Accounts: user.Accounts.Select(account => new AccountResponseDto(
                        account.Id,
                        account.AccountNumber,
                        account.Balance,
                        account.AccountBalanceLimit,
                        account.TransactionLimit,
                        account.AccountName,
                        account.Currency,
                        account.AccountType,
                        account.Status,
                        account.CreatedAt,
                        account.UpdatedAt,
                        SentTransactions: account.SentTransactions.Select(transaction => new TransactionResponseDto(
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
                        )).ToList(),
                        ReceivedTransactions: account.ReceivedTransactions.Select(transaction => new TransactionResponseDto(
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
                        )).ToList()
                    )).ToList()
                ))
                .ToListAsync(cancellationToken);

            return TypedResults.Ok(userDtos);
        }).WithName("GetUsers").WithSummary("Get all users with optional filtering/pagination");

        #endregion

        #region GET USER BY EMAIL

        group.MapGet("/{email}", async Task<Results<Ok<UserDto>, ProblemHttpResult>>
            (string email, ImpulseTransactContext dbContext, CancellationToken cancellationToken) =>
        {
            var normalizedEmail = email.Trim().ToLowerInvariant();

            var userDto = await dbContext.Users
                .AsNoTracking()
                .Where(user => user.Email == normalizedEmail)
                .Select(user => new UserDto(
                    user.Id,
                    user.Email,
                    user.FirstName,
                    user.LastName,
                    user.CreatedAt,
                    user.ImageUrl,
                    Image: user.StoredFiles
                        .OrderByDescending(file => file.Id)
                        .Select(file => new StoredFileResponseDto(
                            file.Id, file.FileName, file.ContentType, file.UploadedAt))
                        .FirstOrDefault(),
                    user.UserType,
                    Accounts: user.Accounts.Select(account => new AccountResponseDto(
                        account.Id,
                        account.AccountNumber,
                        account.Balance,
                        account.AccountBalanceLimit,
                        account.TransactionLimit,
                        account.AccountName,
                        account.Currency,
                        account.AccountType,
                        account.Status,
                        account.CreatedAt,
                        account.UpdatedAt,
                        SentTransactions: account.SentTransactions.Select(transaction => new TransactionResponseDto(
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
                        )).ToList(),
                        ReceivedTransactions: account.ReceivedTransactions.Select(transaction => new TransactionResponseDto(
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
                        )).ToList()
                    )).ToList()
                ))
                .FirstOrDefaultAsync(cancellationToken);

            if (userDto is null)
            {
                return TypedResults.Problem(
                    statusCode: 404,
                    title: "User not found",
                    detail: $"No user with email: {email} was found.",
                    instance: $"{baseRoute}/{email}"
                );
            }

            return TypedResults.Ok(userDto);
        }).WithName("GetUserByEmail").WithSummary("Get a user by their email address");

        #endregion

        #region CREATE USER

        group.MapPost("/", async Task<Results<CreatedAtRoute<UserDto>,
            Conflict<string>, BadRequest<string>>> ([FromForm] CreateUserRequest newUser,
            ImpulseTransactContext dbContext, IFileService fileService,
            CancellationToken cancellationToken, IPasswordHasher<User> passwordHasher) =>
        {
            if (string.IsNullOrWhiteSpace(newUser.Email))
            {
                return TypedResults.BadRequest("Email cannot be empty or whitespace.");
            }

            if (string.IsNullOrWhiteSpace(newUser.FirstName))
            {
                return TypedResults.BadRequest("First name cannot be empty or whitespace.");
            }

            if (string.IsNullOrWhiteSpace(newUser.LastName))
            {
                return TypedResults.BadRequest("Last name cannot be empty or whitespace.");
            }

            if (!Enum.IsDefined(newUser.CreateAccountRequest.Currency)
                || !Enum.IsDefined(newUser.CreateAccountRequest.AccountType))
            {
                return TypedResults.BadRequest("Currency or account type is invalid.");
            }

            if (newUser.Image is not null
                && (newUser.Image.File is null
                    || newUser.Image.File.Length == 0
                    || newUser.Image.File.Length > FileService.MaxFileSizeBytes))
            {
                return TypedResults.BadRequest("Image must be between 1 byte and 5 MB.");
            }

            var normalizedEmail = newUser.Email.Trim().ToLowerInvariant();
            var emailExists = await dbContext.Users
                .AnyAsync(user => user.Email == normalizedEmail, cancellationToken);

            if (emailExists)
            {
                return TypedResults.Conflict($"User with email {newUser.Email} exists");
            }

            var user = new User
            {
                Email = normalizedEmail,
                FirstName = newUser.FirstName,
                LastName = newUser.LastName,
                ImageUrl = newUser.ImageUrl,
                CreatedAt = DateTimeOffset.UtcNow,
            };
            
            // Hash password
            user.PasswordHash = passwordHasher.HashPassword(user, newUser.Password);

            user.Accounts.Add(new Account
            {
                AccountNumber = GenerateAccountNumber(),
                AccountName = newUser.CreateAccountRequest.AccountName,
                AccountType = newUser.CreateAccountRequest.AccountType,
                Currency = newUser.CreateAccountRequest.Currency,
                CreatedAt = DateTimeOffset.UtcNow,
            });

            dbContext.Users.Add(user);

            // Prevent duplicate emails from duplicate requests passing before either one saves to the database.
            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException e)
            {
                return TypedResults.Conflict(">" + e.Message + "<");
            }

            StoredFileResponseDto? uploadedImage = null;
            if (newUser.Image is not null)
            {
                uploadedImage = await fileService.UploadFileAsync(
                    newUser.Image, user.Id, cancellationToken);
                if (uploadedImage is null)
                {
                    return TypedResults.BadRequest("Image must be between 1 byte and 5 MB.");
                }

                user.ImageUrl = $"/api/files/{uploadedImage.Id}";
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            var frontEndUser = new UserDto(
                Id: user.Id,
                FirstName: user.FirstName,
                LastName: user.LastName,
                CreatedAt: user.CreatedAt,
                ImageUrl: user.ImageUrl,
                Image: uploadedImage,
                UserType: user.UserType,
                Email: user.Email,
                Accounts: user.Accounts
                    .Select(account => new AccountResponseDto(
                        account.Id,
                        account.AccountNumber,
                        account.Balance,
                        account.AccountBalanceLimit,
                        account.TransactionLimit,
                        account.AccountName,
                        account.Currency,
                        account.AccountType,
                        account.Status,
                        account.CreatedAt,
                        account.UpdatedAt,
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
                        )
                    ))
                    .ToList());

            return TypedResults.CreatedAtRoute(
                value: frontEndUser, routeName: GetUserByEmailEndpointName,
                routeValues: new { email = frontEndUser.Email });
        }).WithName("CreateUser").WithSummary("Create a new user");

        #endregion

        #region UPDATE USER (PATCH)

        group.MapPatch("/{id:guid}", async Task<Results<NoContent,
            ProblemHttpResult, BadRequest<string>>> (Guid id, [FromForm] UpdateUserRequest updatedUserDetails,
            ImpulseTransactContext dbContext, IFileService fileService, CancellationToken cancellationToken) =>
        {
            if (updatedUserDetails.FirstName is null
                && updatedUserDetails.LastName is null
                && updatedUserDetails.ImageUrl is null
                && updatedUserDetails.Image is null)
            {
                return TypedResults.BadRequest("At least one field must be provided to update.");
            }

            if (updatedUserDetails.FirstName is not null &&
                string.IsNullOrWhiteSpace(updatedUserDetails.FirstName))
            {
                return TypedResults.BadRequest("First name cannot be empty or whitespace.");
            }

            if (updatedUserDetails.LastName is not null &&
                string.IsNullOrWhiteSpace(updatedUserDetails.LastName))
            {
                return TypedResults.BadRequest("Last name cannot be empty or whitespace.");
            }

            if (updatedUserDetails.ImageUrl is not null &&
                string.IsNullOrWhiteSpace(updatedUserDetails.ImageUrl))
            {
                return TypedResults.BadRequest("Image URL cannot be empty or whitespace.");
            }

            if (updatedUserDetails.Image is not null &&
                (updatedUserDetails.Image.File.Length == 0
                    || updatedUserDetails.Image.File.Length > FileService.MaxFileSizeBytes))
            {
                return TypedResults.BadRequest("Image must be between 1 byte and 5 MB.");
            }

            var existingUser = await dbContext.Users.FindAsync(id, cancellationToken);

            if (existingUser is null)
            {
                return TypedResults.Problem(
                    statusCode: 404,
                    title: "User not found",
                    detail: $"No user with ID {id} was found.",
                    instance: $"{baseRoute}/{id}"
                );
            }

            if (updatedUserDetails.FirstName is not null)
            {
                existingUser.FirstName = updatedUserDetails.FirstName;
            }

            if (updatedUserDetails.LastName is not null)
            {
                existingUser.LastName = updatedUserDetails.LastName;
            }

            if (updatedUserDetails.ImageUrl is not null)
            {
                existingUser.ImageUrl = updatedUserDetails.ImageUrl.Trim();
            }

            await dbContext.SaveChangesAsync(cancellationToken);

            if (updatedUserDetails.Image is not null)
            {
                var uploadedImage = await fileService.UploadFileAsync(
                    updatedUserDetails.Image, existingUser.Id, cancellationToken);
                if (uploadedImage is null)
                {
                    return TypedResults.BadRequest("The image could not be stored for this user.");
                }

                existingUser.ImageUrl = $"/api/files/{uploadedImage.Id}";
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            return TypedResults.NoContent();
        }).WithName("UpdateUserPatch").WithSummary("Update an existing user");

        #endregion

        #region UPDATE USER(PUT)

        group.MapPut("/{id:guid}", async Task<Results<NoContent,
            ProblemHttpResult, BadRequest<string>>> (Guid id, [FromForm] UpdateFullyUserRequest updatedUserDetails,
            ImpulseTransactContext dbContext, IFileService fileService, CancellationToken cancellationToken) =>
        {
            if (string.IsNullOrWhiteSpace(updatedUserDetails.FirstName))
            {
                return TypedResults.BadRequest("First name cannot be empty or whitespace.");
            }

            if (string.IsNullOrWhiteSpace(updatedUserDetails.LastName))
            {
                return TypedResults.BadRequest("Last name cannot be empty or whitespace.");
            }

            if (updatedUserDetails.Image is not null
                && (updatedUserDetails.Image.File is null
                    || updatedUserDetails.Image.File.Length == 0
                    || updatedUserDetails.Image.File.Length > FileService.MaxFileSizeBytes))
            {
                return TypedResults.BadRequest("Image must be between 1 byte and 5 MB.");
            }

            if (updatedUserDetails.ImageUrl is not null
                && string.IsNullOrWhiteSpace(updatedUserDetails.ImageUrl))
            {
                return TypedResults.BadRequest("Image URL cannot be empty or whitespace.");
            }

            var existingUser = await dbContext.Users.FindAsync(id, cancellationToken);

            if (existingUser is null)
            {
                return TypedResults.Problem(
                    statusCode: 404,
                    title: "User not found",
                    detail: $"No user with ID {id} was found.",
                    instance: $"{baseRoute}/{id}"
                );
            }

            existingUser.FirstName = updatedUserDetails.FirstName;
            existingUser.LastName = updatedUserDetails.LastName;
            if (updatedUserDetails.ImageUrl is not null)
            {
                existingUser.ImageUrl = updatedUserDetails.ImageUrl.Trim();
            }
            await dbContext.SaveChangesAsync(cancellationToken);

            if (updatedUserDetails.Image is not null)
            {
                var uploadedImage = await fileService.UploadFileAsync(
                    updatedUserDetails.Image, existingUser.Id, cancellationToken);
                if (uploadedImage is null)
                {
                    return TypedResults.BadRequest("Image must be between 1 byte and 5 MB.");
                }

                existingUser.ImageUrl = $"/api/files/{uploadedImage.Id}";
                await dbContext.SaveChangesAsync(cancellationToken);
            }

            return TypedResults.NoContent();
        }).WithName("UpdateUserPut").WithSummary("Update an existing user");

        #endregion

        #region DELETE USER

        group.MapDelete("/{id:guid}",
            async Task<Results<NoContent, ProblemHttpResult>> (Guid id,
                ImpulseTransactContext dbContext, CancellationToken cancellationToken) =>
            {
                var existingUser = await dbContext.Users.FindAsync(id, cancellationToken);

                if (existingUser is null)
                {
                    return TypedResults.Problem(
                        statusCode: 404,
                        title: "User not found",
                        detail: $"No User with ID: {id} was found.",
                        instance: $"{baseRoute}/{id}"
                    );
                }

                dbContext.Users.Remove(existingUser);
                await dbContext.SaveChangesAsync(cancellationToken);

                return TypedResults.NoContent();
            }).WithName("DeleteUser").WithSummary("Delete an existing user");

        #endregion
    }

    private static string GenerateAccountNumber() =>
        Random.Shared.NextInt64(1_000_000_000L, 10_000_000_000L).ToString();
}