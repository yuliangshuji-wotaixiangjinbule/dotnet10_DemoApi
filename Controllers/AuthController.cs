using DemoApi.Extensions;
using DemoApi.Models.Common;
using DemoApi.Models.DTO;
using DemoApi.Models.VO;
using DemoApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using static DemoApi.Models.Common.Exceptions.BusinessException;

namespace DemoApi.Controllers
{
    /// <summary>
    /// 认证接口：注册、登录、刷新令牌、修改密码、退出登录与当前用户信息。
    /// 除登录/注册/刷新外，其余接口均需携带 Bearer 令牌
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [ApiExplorerSettings(GroupName = "auth")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly IUserService _userService;
        private readonly ICurrentUserService _currentUser;
        private readonly IConfiguration _configuration;

        public AuthController(
            IAuthService authService,
            IUserService userService,
            ICurrentUserService currentUser,
            IConfiguration configuration)
        {
            _authService = authService;
            _userService = userService;
            _currentUser = currentUser;
            _configuration = configuration;
        }

        /// <summary>
        /// 注册并登录（匿名），注册的用户固定为普通角色。
        /// 可通过配置 Auth:AllowRegister = false 关闭
        /// </summary>
        /// <param name="dto">注册参数</param>
        /// <param name="cancellationToken">请求取消令牌</param>
        [AllowAnonymous]
        [EnableRateLimiting(ServiceExtensions.AuthRateLimitPolicy)]
        [HttpPost("register")]
        public async Task<ApiResponse<TokenVO>> Register([FromBody] UserCreateDto dto, CancellationToken cancellationToken)
        {
            if (!_configuration.GetValue("Auth:AllowRegister", true))
            {
                throw new ForbiddenException("注册功能已关闭，请联系管理员创建账号");
            }

            return ApiResponse.Ok(await _authService.RegisterAsync(dto, cancellationToken), "注册成功");
        }

        /// <summary>
        /// 登录（匿名）
        /// </summary>
        /// <param name="dto">用户名与密码</param>
        /// <param name="cancellationToken">请求取消令牌</param>
        [AllowAnonymous]
        [EnableRateLimiting(ServiceExtensions.AuthRateLimitPolicy)]
        [HttpPost("login")]
        public async Task<ApiResponse<TokenVO>> Login([FromBody] LoginDto dto, CancellationToken cancellationToken)
        {
            return ApiResponse.Ok(await _authService.LoginAsync(dto, cancellationToken), "登录成功");
        }

        /// <summary>
        /// 刷新访问令牌（匿名），刷新令牌会同时轮换
        /// </summary>
        /// <param name="dto">刷新令牌</param>
        /// <param name="cancellationToken">请求取消令牌</param>
        [AllowAnonymous]
        [EnableRateLimiting(ServiceExtensions.AuthRateLimitPolicy)]
        [HttpPost("refresh")]
        public async Task<ApiResponse<TokenVO>> Refresh([FromBody] RefreshTokenDto dto, CancellationToken cancellationToken)
        {
            return ApiResponse.Ok(await _authService.RefreshAsync(dto, cancellationToken), "刷新成功");
        }

        /// <summary>
        /// 修改当前用户密码：验证原密码，成功后返回新令牌，其他设备的刷新令牌失效
        /// </summary>
        /// <param name="dto">原密码与新密码</param>
        /// <param name="cancellationToken">请求取消令牌</param>
        [Authorize]
        [HttpPost("change-password")]
        public async Task<ApiResponse<TokenVO>> ChangePassword([FromBody] ChangePasswordDto dto, CancellationToken cancellationToken)
        {
            var userId = _currentUser.UserId ?? throw new UnauthorizedException();
            return ApiResponse.Ok(await _authService.ChangePasswordAsync(userId, dto, cancellationToken), "密码修改成功");
        }

        /// <summary>
        /// 退出登录，吊销当前会话的刷新令牌（其他设备不受影响）
        /// </summary>
        /// <param name="cancellationToken">请求取消令牌</param>
        [Authorize]
        [HttpPost("logout")]
        public async Task<ApiResponse> Logout(CancellationToken cancellationToken)
        {
            var userId = _currentUser.UserId ?? throw new UnauthorizedException();
            await _authService.LogoutAsync(userId, _currentUser.SessionId, cancellationToken);
            return ApiResponse.Ok("退出登录成功");
        }

        /// <summary>
        /// 获取当前登录用户信息
        /// </summary>
        /// <param name="cancellationToken">请求取消令牌</param>
        [Authorize]
        [HttpGet("me")]
        public async Task<ApiResponse<UserVO>> Me(CancellationToken cancellationToken)
        {
            var userId = _currentUser.UserId ?? throw new UnauthorizedException();
            return ApiResponse.Ok(await _userService.GetByIdAsync(userId, cancellationToken));
        }
    }
}