using Microsoft.AspNetCore.Identity;
using Impulse_Transact.Models;

namespace Impulse_Transact.Services
{
    public interface IRefreshTokenService
    {
        Task<RefreshTokenResult> CreateAsync(
            Guid userId,
            CancellationToken cancellationToken,
            User user
            );

        Task<RefreshTokenResult?> RotateAsync(
            string refreshToken,
            CancellationToken cancellationToken
            );

        Task RevokeAsync(
            string refreshToken,
            CancellationToken cancellationToken
            );
    }
}
