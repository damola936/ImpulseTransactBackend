using Impulse_Transact.DTOs;
using Impulse_Transact.Models;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;

namespace Impulse_Transact.Services
{
    public interface IImpulseAuthenticationService
    {
        Task<Results<Ok<LoginResponseDto>, BadRequest<string>, UnauthorizedHttpResult>> LoginAsync(LoginRequestDto loginRequest,
            CancellationToken cancellationToken, IPasswordHasher<User> passwordHasher,
              IAccessTokenService authenticationService, IRefreshTokenService refreshTokenService);
    }
}
