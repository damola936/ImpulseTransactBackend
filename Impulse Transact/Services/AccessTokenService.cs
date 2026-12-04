using Impulse_Transact.Models;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace Impulse_Transact.Services
{
    public class AccessTokenService : IAccessTokenService
    {
        private readonly JwtSettings _settings;

        public AccessTokenService(IOptions<JwtSettings> options)
        {
            _settings = options.Value;
        }
        public AccessTokenResult CreateAccessToken(User user)
        {
            var now = DateTimeOffset.UtcNow;
            var expiresAt = now.AddMinutes(_settings.ExpiryMinutes);

            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.Key)); // encode the key to bytes
            var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256); // create signing credentials using the key and HMAC SHA256 algorithm

            var token = new JwtSecurityToken(
                issuer: _settings.Issuer,
                audience: _settings.Audience,
                claims: claims,
                notBefore: now.UtcDateTime,
                expires: expiresAt.UtcDateTime,
                signingCredentials: credentials
                );

            string accessToken = new JwtSecurityTokenHandler().WriteToken(token);

            return new AccessTokenResult(accessToken, expiresAt);
        }
    }
}
