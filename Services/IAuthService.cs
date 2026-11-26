using DemoApi.Models.DTO;
using DemoApi.Models.VO;

namespace DemoApi.Services
{
    /// <summary>
    /// 认证服务：注册、登录、刷新令牌、修改密码与退出登录
    /// </summary>
    public interface IAuthService
    {
        /// <summary>
        /// 注册新用户并直接签发令牌
        /// </summary>
        Task<TokenVO> RegisterAsync(UserCreateDto dto, CancellationToken cancellationToken = default);

        /// <summary>
        /// 登录，账号为用户名
        /// </summary>
        Task<TokenVO> LoginAsync(LoginDto dto, CancellationToken cancellationToken = default);

        /// <summary>
        /// 用刷新令牌换取新的令牌（刷新令牌会同时轮换）
        /// </summary>
        Task<TokenVO> RefreshAsync(RefreshTokenDto dto, CancellationToken cancellationToken = default);

        /// <summary>
        /// 修改当前用户密码：验证原密码，成功后轮换令牌（其他会话的刷新令牌失效）
        /// </summary>
        Task<TokenVO> ChangePasswordAsync(int userId, ChangePasswordDto dto, CancellationToken cancellationToken = default);

        /// <summary>
        /// 退出登录：吊销当前会话的刷新令牌；无法识别会话时吊销该用户全部会话
        /// </summary>
        Task LogoutAsync(int userId, int? sessionId, CancellationToken cancellationToken = default);
    }
}