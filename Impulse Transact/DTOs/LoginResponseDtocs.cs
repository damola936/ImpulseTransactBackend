namespace Impulse_Transact.DTOs;

public sealed record LoginResponseDto(
    string AccessToken,
    string RefreshToken,
    DateTimeOffset AccessTokenExpiresAt
);