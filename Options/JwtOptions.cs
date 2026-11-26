namespace DemoApi.Options
{
    /// <summary>
    /// JWT 配置项，对应 appsettings.json 的 Jwt 节点
    /// </summary>
    public class JwtOptions
    {
        /// <summary>
        /// 配置节点名称
        /// </summary>
        public const string SectionName = "Jwt";

        /// <summary>
        /// 令牌签发者
        /// </summary>
        public string Issuer { get; set; } = "DemoApi";

        /// <summary>
        /// 令牌受众
        /// </summary>
        public string Audience { get; set; } = "DemoApiClient";

        /// <summary>
        /// 签名密钥，至少 32 个字符；生产环境应通过环境变量或 User Secrets 注入，不要提交到仓库
        /// </summary>
        public string SecretKey { get; set; } = string.Empty;

        /// <summary>
        /// 访问令牌有效期（分钟）
        /// </summary>
        public int AccessTokenMinutes { get; set; } = 120;

        /// <summary>
        /// 刷新令牌有效期（天）
        /// </summary>
        public int RefreshTokenDays { get; set; } = 7;
    }
}
