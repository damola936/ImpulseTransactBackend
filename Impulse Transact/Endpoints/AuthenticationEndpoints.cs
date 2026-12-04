using Impulse_Transact.Data;
using Impulse_Transact.DTOs;
using Impulse_Transact.Models;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Impulse_Transact.Endpoints;
using Impulse_Transact.Services;

public static class AuthenticationEndpoints
{
    public static void MapAuthenticationEndpoints(this WebApplication app)
    {
        const string baseRoute = "/api/auth";
        var group = app.MapGroup(baseRoute).WithTags("Authentication");

        group.MapPost("/login", async Task<Results<Ok<LoginResponseDto>, BadRequest<string>, UnauthorizedHttpResult>> (
            LoginRequestDto loginRequest, IImpulseAuthenticationService impulseAuthenticationService,
            IPasswordHasher<User> passwordHasher, CancellationToken cancellationToken, 
            IAccessTokenService accessTokenService, IRefreshTokenService refreshTokenService) =>
        {
            return await impulseAuthenticationService.LoginAsync(
                loginRequest, cancellationToken, passwordHasher, accessTokenService, refreshTokenService);
        }).WithName("Login").WithSummary("Log in by email")
        .WithDescription("Authenticates a user by their email address and password, returning a JWT access token and refresh token upon successful login.");

        group.MapPost("/signup", async Task<Results<Ok<SignUpResponseDto>, BadRequest<string>>>(
            [FromForm] SignUpRequestDto signUpRequest, ImpulseTransactContext dbContext,
            IPasswordHasher<User> passwordHasher, IFileService fileService,
            CancellationToken cancellationToken) => {
                
                if(signUpRequest.FirstName is null)
                {
                    return TypedResults.BadRequest("First Name cannot be empty");
                }

                if (signUpRequest.LastName is null)
                {
                    return TypedResults.BadRequest("Last Name cannot be empty");
                }

                if (signUpRequest.Password is null)
                {
                    return TypedResults.BadRequest("Password cannot be empty");
                }

                if(signUpRequest.AccountName is null)
                {
                    return TypedResults.BadRequest("Account Name cannot be empty");
                }

                if(signUpRequest.FirstName is not null 
                && string.IsNullOrWhiteSpace(signUpRequest.FirstName))
                {
                    return TypedResults.BadRequest("First Name cannot be whitespace");
                }

                if (signUpRequest.LastName is not null
                && string.IsNullOrWhiteSpace(signUpRequest.LastName))
                {
                    return TypedResults.BadRequest("Last Name cannot be whitespace");
                }

                if (signUpRequest.Password is not null
                && string.IsNullOrWhiteSpace(signUpRequest.Password))
                {
                    return TypedResults.BadRequest("Password cannot be whitespace");
                }

                if (string.IsNullOrWhiteSpace(signUpRequest.AccountName))
                {
                    return TypedResults.BadRequest("Account Name cannot be empty");
                }

                if (!Enum.IsDefined(signUpRequest.Currency)
                || !Enum.IsDefined(signUpRequest.AccountType))
                {
                    return TypedResults.BadRequest("Currency or Account Type is invalid");
                }

                if (signUpRequest.Image is not null
                    && (signUpRequest.Image.File is null
                        || signUpRequest.Image.File.Length == 0
                        || signUpRequest.Image.File.Length > FileService.MaxFileSizeBytes))
                {
                    return TypedResults.BadRequest("Image must be between 1 byte and 5 MB.");
                }

                var normalizedEmail = signUpRequest.Email.Trim().ToLowerInvariant();
                var emailExists = await dbContext.Users
                .AnyAsync(user => user.Email == normalizedEmail, cancellationToken);

                if (emailExists)
                {
                    return TypedResults.BadRequest("Email is already registered");
                }

                var now = DateTimeOffset.UtcNow;
                var user = new User
                {
                    FirstName = signUpRequest.FirstName!,
                    LastName = signUpRequest.LastName!,
                    Email = normalizedEmail,
                    PasswordHash = string.Empty,
                    CreatedAt = now,
                    ImageUrl = signUpRequest.ImageUrl
                };

                var account = new Account
                {
                    AccountName = signUpRequest.AccountName,
                    AccountNumber = GenerateAccountNumber(),
                    AccountType = signUpRequest.AccountType,
                    Currency = signUpRequest.Currency,
                    CreatedAt = now,
                    User = user
                };

                user.Accounts = new List<Account> { account };

                user.PasswordHash = passwordHasher.HashPassword(user, signUpRequest.Password!);
                dbContext.Users.Add(user);

                await dbContext.SaveChangesAsync(cancellationToken);

                StoredFileResponseDto? uploadedImage = null;
                if (signUpRequest.Image is not null)
                {
                    uploadedImage = await fileService.UploadFileAsync(
                        signUpRequest.Image, user.Id, cancellationToken);
                    if (uploadedImage is null)
                    {
                        return TypedResults.BadRequest("Image must be between 1 byte and 5 MB.");
                    }

                    user.ImageUrl = $"/api/files/{uploadedImage.Id}";
                    await dbContext.SaveChangesAsync(cancellationToken);
                }

                return TypedResults.Ok(
                    new SignUpResponseDto(
                        AccountNumber: account.AccountNumber,
                        Email: user.Email,
                        ImageUrl: user.ImageUrl,
                        Image: uploadedImage
                        )
                    );
        }).DisableAntiforgery().WithName("SignUp").WithSummary("Sign up user to the database")
        .WithDescription("Signs up a user and return the created details.");

    }
    private static string GenerateAccountNumber() =>
    Random.Shared.NextInt64(1_000_000_000L, 10_000_000_000L).ToString();
}