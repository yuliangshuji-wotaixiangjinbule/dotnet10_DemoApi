namespace DemoApi.Services
{
    /// <summary>
    /// 当前登录用户上下文：从 JWT Claims 中读取用户信息，
    /// 供审计字段、数据权限等场景使用
    /// </summary>
    public interface ICurrentUserService
    {
        /// <summary>
        /// 当前请求是否已完成身份认证
        /// </summary>
        bool IsAuthenticated { get; }

        /// <summary>
        /// 当前登录用户 ID，未登录时为 null
        /// </summary>
        int? UserId { get; }

        /// <summary>
        /// 当前会话 ID（accessToken 的 sid claim），未登录或旧令牌无该 claim 时为 null
        /// </summary>
        int? SessionId { get; }

        /// <summary>
        /// 当前登录用户邮箱，未登录或未填写时为 null
        /// </summary>
        string? Email { get; }

        /// <summary>
        /// 当前登录用户账号（用户名），未登录时为 null
        /// </summary>
        string? UserName { get; }

        /// <summary>
        /// 当前登录用户姓名，未登录时为 null
        /// </summary>
        string? Name { get; }

        /// <summary>
        /// 当前请求追踪 ID，无请求上下文时为 null
        /// </summary>
        string? TraceId { get; }

        /// <summary>
        /// 客户端来源 IP，无请求上下文时为 null
        /// </summary>
        string? RemoteIp { get; }
    }
}
