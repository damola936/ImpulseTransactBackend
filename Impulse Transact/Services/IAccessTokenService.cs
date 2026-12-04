using Impulse_Transact.Models;

namespace Impulse_Transact.Services
{
    public interface IAccessTokenService
    {
        AccessTokenResult CreateAccessToken(User user);
    }
}
