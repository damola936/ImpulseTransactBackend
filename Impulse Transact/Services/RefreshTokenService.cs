using Impulse_Transact.Data;
using Impulse_Transact.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace Impulse_Transact.Services
{
    public class RefreshTokenService : IRefreshTokenService
    {
        private readonly ImpulseTransactContext _dbContext;

        public RefreshTokenService(ImpulseTransactContext dbContext)
        {
            _dbContext = dbContext;
        }
        public async Task<RefreshTokenResult> CreateAsync(Guid userId, CancellationToken cancellationToken,
           User user)
        {
            // Create Hashed refresh token and store it in the database with the userId and expiration date
            var rawToken = GenerateRawToken();
            var tokenHash = HashToken(rawToken);
            DateTimeOffset expiresAt = DateTimeOffset.UtcNow.AddDays(30); // Replace with actual expiration logic
            Guid Id = Guid.NewGuid();
            var now = DateTimeOffset.UtcNow;

            RefreshToken token = new RefreshToken
            {
                Id = Id,
                UserId = userId,
                TokenHash = tokenHash,
                ExpiresAt = expiresAt,
                CreatedAt = now
            };

            _dbContext.RefreshTokens.Add(token);
            await _dbContext.SaveChangesAsync(cancellationToken);

            // Return the raw token string (not a RefreshToken object)
            return new RefreshTokenResult(rawToken, expiresAt);
        }

        public async Task<RefreshTokenResult?> RotateAsync(string refreshToken, CancellationToken cancellationToken)
        {
            var now = DateTimeOffset.UtcNow;
            var token = await _dbContext.RefreshTokens.SingleOrDefaultAsync(t => t.TokenHash == refreshToken, cancellationToken);

            if (token is null || !token.IsActive)
            {
                return null;
            }

            token.RevokedAt = DateTimeOffset.UtcNow;

            var replacementRawToken = GenerateRawToken();
            var replacementHash = HashToken(replacementRawToken);

            var replacement = new RefreshToken
            {
                Id = Guid.NewGuid(),
                UserId = token.UserId,
                TokenHash = replacementHash,
                CreatedAt = DateTimeOffset.UtcNow,
                ExpiresAt = DateTimeOffset.UtcNow.AddDays(30)
            };

            token.ReplacedByTokenHash = replacementHash;

            _dbContext.RefreshTokens.Add(replacement);
            await _dbContext.SaveChangesAsync(cancellationToken);

            return new RefreshTokenResult(
                replacementRawToken,
                replacement.ExpiresAt);
        }

        public async Task RevokeAsync(string refreshToken, CancellationToken cancellationToken)
        {
            var now = DateTimeOffset.UtcNow;
            var token = await _dbContext.RefreshTokens.SingleOrDefaultAsync(t => t.TokenHash == refreshToken, cancellationToken);

            if(token is not null)
            {
                token.RevokedAt = now;
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
        }

        private string GenerateRawToken()
        {
            return WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(64));
        }

        private string HashToken(string token)
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
        }
    }

}
