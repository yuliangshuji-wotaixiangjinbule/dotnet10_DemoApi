using DemoApi.Models.Entity;

namespace DemoApi.Services
{
    /// <summary>
    /// 访问令牌生成结果
    /// </summary>
    /// <param name="Token">JWT 字符串</param>
    /// <param name="ExpiresAt">过期时间（UTC）</param>
    public readonly record struct AccessTokenResult(string Token, DateTime ExpiresAt);

    /// <summary>
    /// 令牌服务：负责签发访问令牌、生成并哈希刷新令牌
    /// </summary>
    public interface ITokenService
    {
        /// <summary>
        /// 为指定用户签发访问令牌（携带会话 ID，用于按会话退出登录）
        /// </summary>
        AccessTokenResult CreateAccessToken(User user, int sessionId);

        /// <summary>
        /// 生成随机刷新令牌（原始值只返回给客户端一次）
        /// </summary>
        string CreateRefreshToken();

        /// <summary>
        /// 计算刷新令牌的哈希，用于数据库存储与查询
        /// </summary>
        string HashRefreshToken(string refreshToken);

        /// <summary>
        /// 刷新令牌有效期
        /// </summary>
        TimeSpan RefreshTokenLifetime { get; }
    }
}
