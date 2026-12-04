namespace Impulse_Transact.Services
{
    public sealed record AccessTokenResult(
        string AccessToken,
        DateTimeOffset ExpiresAt
        );
}
