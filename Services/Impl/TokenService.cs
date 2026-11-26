using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using DemoApi.Models.Entity;
using DemoApi.Options;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace DemoApi.Services.Impl
{
    /// <summary>
    /// 令牌服务实现：HS256 对称签名，刷新令牌为 64 字节随机数（Base64Url 编码），
    /// 数据库只保存其 SHA256 哈希
    /// </summary>
    public class TokenService : ITokenService
    {
        private readonly JwtOptions _options;
        private readonly SymmetricSecurityKey _signingKey;

        public TokenService(IOptions<JwtOptions> options)
        {
            _options = options.Value;
            _signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SecretKey));
        }

        public TimeSpan RefreshTokenLifetime => TimeSpan.FromDays(Math.Max(1, _options.RefreshTokenDays));

        public AccessTokenResult CreateAccessToken(User user, int sessionId)
        {
            var now = DateTime.UtcNow;
            var expiresAt = now.AddMinutes(Math.Max(1, _options.AccessTokenMinutes));

            // 直接使用标准 JWT claim 名称（sub/email/name），
            // 与 JwtBearer 的 MapInboundClaims = false 保持一致
            var claims = new List<Claim>
            {
                new("sub", user.Id.ToString()),
                new("jti", Guid.NewGuid().ToString()),
                new("sid", sessionId.ToString()),
                new("role", user.Role),
                new("preferred_username", user.UserName ?? string.Empty),
                new("name", user.Name ?? string.Empty),
                new("email", user.Email ?? string.Empty)
            };

            var token = new JwtSecurityToken(
                issuer: _options.Issuer,
                audience: _options.Audience,
                claims: claims,
                notBefore: now,
                expires: expiresAt,
                signingCredentials: new SigningCredentials(_signingKey, SecurityAlgorithms.HmacSha256));

            return new AccessTokenResult(new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
        }

        public string CreateRefreshToken()
        {
            return Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(64));
        }

        public string HashRefreshToken(string refreshToken)
        {
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));
        }
    }
}
