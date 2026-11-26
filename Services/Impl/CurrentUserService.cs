using System.Security.Claims;

namespace DemoApi.Services.Impl
{
    /// <summary>
    /// 从 HttpContext.User 的 JWT Claims 中读取当前登录用户，
    /// claim 名称与 TokenService 签发时保持一致
    /// </summary>
    public class CurrentUserService : ICurrentUserService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CurrentUserService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;

        public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

        public int? UserId
        {
            get
            {
                var value = Principal?.FindFirst("sub")?.Value;
                return int.TryParse(value, out var userId) ? userId : null;
            }
        }

        public int? SessionId
        {
            get
            {
                var value = Principal?.FindFirst("sid")?.Value;
                return int.TryParse(value, out var sessionId) ? sessionId : null;
            }
        }

        public string? Email => Principal?.FindFirst("email")?.Value;

        public string? UserName => Principal?.FindFirst("preferred_username")?.Value;

        public string? Name => Principal?.FindFirst("name")?.Value ?? Principal?.Identity?.Name;

        public string? TraceId => _httpContextAccessor.HttpContext?.TraceIdentifier;

        public string? RemoteIp => _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
    }
}
