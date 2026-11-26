namespace DemoApi.Models.VO
{
    /// <summary>
    /// 令牌响应对象
    /// </summary>
    public class TokenVO
    {
        /// <summary>
        /// 令牌类型，固定为 Bearer
        /// </summary>
        public string TokenType { get; set; } = "Bearer";

        /// <summary>
        /// 访问令牌，请求头中通过 Authorization: Bearer {AccessToken} 传递
        /// </summary>
        public string AccessToken { get; set; } = string.Empty;

        /// <summary>
        /// 刷新令牌，访问令牌过期后用它换取新令牌
        /// </summary>
        public string RefreshToken { get; set; } = string.Empty;

        /// <summary>
        /// 访问令牌剩余有效期（秒）
        /// </summary>
        public int ExpiresIn { get; set; }

        /// <summary>
        /// 访问令牌过期时间（UTC）
        /// </summary>
        public DateTime ExpiresAt { get; set; }
    }
}
