using Impulse_Transact.Data;
using Impulse_Transact.DTOs;
using Impulse_Transact.Models;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Impulse_Transact.Services
{
    public class AuthenticationService : IImpulseAuthenticationService
    {
        private readonly ImpulseTransactContext _dbContext;
        
        public AuthenticationService(ImpulseTransactContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<Results<Ok<LoginResponseDto>, BadRequest<string>,
            UnauthorizedHttpResult>> LoginAsync(LoginRequestDto loginRequest,
            CancellationToken cancellationToken, IPasswordHasher<User> passwordHasher,
              IAccessTokenService accessTokenService,
             IRefreshTokenService refreshTokenService)
        {
            var query = _dbContext.Users.AsQueryable();
            
            if(loginRequest.Email is not null && string.IsNullOrWhiteSpace(loginRequest.Email))
                return TypedResults.BadRequest("Email cannot be whitespace.");
            
            if(loginRequest.Password is not null && string.IsNullOrWhiteSpace(loginRequest.Password))
                return TypedResults.BadRequest("Password cannot be whitespace.");
            
            if(string.IsNullOrWhiteSpace(loginRequest.Email))
                return TypedResults.Unauthorized();
            
            if(string.IsNullOrWhiteSpace(loginRequest.Password))
                return TypedResults.Unauthorized();

            var normalizedEmail = loginRequest.Email.Trim().ToLowerInvariant();

            var user = await query
                .Include(user => user.Accounts)
                .SingleOrDefaultAsync(
                    user => user.Email == normalizedEmail,
                    cancellationToken);

            if (user is null)
            {
                return TypedResults.BadRequest("No account found with that email address.");
            }
            
            // Verify hashed password
            var verifyPassword = passwordHasher.VerifyHashedPassword(
                user, user.PasswordHash, loginRequest.Password);

            if (verifyPassword == PasswordVerificationResult.Failed)
            {
                return TypedResults.BadRequest("Password is incorrect");
            }

            // Create JWT token and refresh token
            var accessToken = accessTokenService.CreateAccessToken(user);
            var refreshToken = await refreshTokenService.CreateAsync(user.Id, cancellationToken, user);

            return TypedResults.Ok(
                new LoginResponseDto(
                    accessToken.AccessToken,
                    refreshToken.RefreshToken,
                    accessToken.ExpiresAt
                    )
                );
        }
    }
}
