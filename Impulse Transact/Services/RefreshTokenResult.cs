namespace Impulse_Transact.Services
{
    public sealed record RefreshTokenResult(
        string RefreshToken,
        DateTimeOffset ExpiresAt
    );
}
