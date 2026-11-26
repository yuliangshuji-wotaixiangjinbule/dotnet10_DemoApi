using DemoApi.Models.DTO;
using DemoApi.Models.Entity;
using DemoApi.Models.VO;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static DemoApi.Models.Common.Exceptions.BusinessException;

namespace DemoApi.Services.Impl
{
    /// <summary>
    /// 认证服务实现：密码使用 PBKDF2（PasswordHasher）校验；
    /// 刷新令牌按会话存表（只存哈希），每次刷新轮换旧会话，
    /// 支持多设备登录、按会话退出、改密/重置吊销与重放检测
    /// </summary>
    public class AuthService : IAuthService
    {
        private readonly AppDbContext _context;
        private readonly IUserService _userService;
        private readonly IPasswordHasher<User> _passwordHasher;
        private readonly ITokenService _tokenService;

        public AuthService(
            AppDbContext context,
            IUserService userService,
            IPasswordHasher<User> passwordHasher,
            ITokenService tokenService)
        {
            _context = context;
            _userService = userService;
            _passwordHasher = passwordHasher;
            _tokenService = tokenService;
        }

        public async Task<TokenVO> RegisterAsync(UserCreateDto dto, CancellationToken cancellationToken = default)
        {
            // 复用用户服务的新增逻辑（用户名唯一性校验 + 密码哈希，角色固定为普通用户）
            var created = await _userService.CreateAsync(dto, cancellationToken);

            // 需要跟踪实体才能写入会话
            var user = await _context.User.FirstAsync(u => u.Id == created.Id, cancellationToken);

            return await IssueTokensAsync(user, cancellationToken);
        }

        public async Task<TokenVO> LoginAsync(LoginDto dto, CancellationToken cancellationToken = default)
        {
            var userName = dto.UserName.Trim();

            var user = await _context.User.FirstOrDefaultAsync(u => u.UserName == userName, cancellationToken);

            // 用户不存在与密码错误返回同样的提示，避免账号被枚举
            if (user?.PasswordHash is null)
            {
                throw new UnauthorizedException("用户名或密码错误");
            }

            var verification = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password);

            if (verification == PasswordVerificationResult.Failed)
            {
                throw new UnauthorizedException("用户名或密码错误");
            }

            // 哈希算法参数升级后自动重写
            if (verification == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash = _passwordHasher.HashPassword(user, dto.Password);
            }

            return await IssueTokensAsync(user, cancellationToken);
        }

        public async Task<TokenVO> RefreshAsync(RefreshTokenDto dto, CancellationToken cancellationToken = default)
        {
            var hash = _tokenService.HashRefreshToken(dto.RefreshToken);
            var now = DateTime.UtcNow;

            var session = await _context.UserRefreshToken.FirstOrDefaultAsync(s => s.TokenHash == hash, cancellationToken);

            if (session is null)
            {
                throw new UnauthorizedException("刷新令牌无效或已过期，请重新登录");
            }

            // 已吊销的令牌再次出现：只有"轮换"吊销才视为重放（可能已泄露），吊销该用户全部会话；
            // 退出/改密吊销后的刷新请求只拒绝本次，不连带其他设备
            if (session.RevokedAt is not null)
            {
                if (session.RevokedReason == UserRefreshToken.ReasonRotated)
                {
                    await RevokeAllSessionsAsync(session.UserId, UserRefreshToken.ReasonReplay, cancellationToken);
                }

                throw new UnauthorizedException("登录状态已失效，请重新登录");
            }

            if (session.ExpiresAt <= now)
            {
                throw new UnauthorizedException("刷新令牌无效或已过期，请重新登录");
            }

            var user = await _context.User.FirstOrDefaultAsync(u => u.Id == session.UserId, cancellationToken)
                ?? throw new UnauthorizedException("登录状态已失效，请重新登录");

            // 轮换：旧会话标记吊销（原因 Rotated），新会话在 IssueTokensAsync 中创建并一并保存
            session.RevokedAt = now;
            session.RevokedReason = UserRefreshToken.ReasonRotated;

            return await IssueTokensAsync(user, cancellationToken);
        }

        public async Task<TokenVO> ChangePasswordAsync(int userId, ChangePasswordDto dto, CancellationToken cancellationToken = default)
        {
            var user = await _context.User.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
                ?? throw new NotFoundException("用户不存在");

            if (user.PasswordHash is null ||
                _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, dto.OldPassword) == PasswordVerificationResult.Failed)
            {
                throw new BusinessLogicException("原密码不正确");
            }

            user.PasswordHash = _passwordHasher.HashPassword(user, dto.NewPassword);

            // 吊销全部旧会话（含当前会话），改密成功后只保留新签发的会话
            await RevokeAllSessionsAsync(userId, UserRefreshToken.ReasonPasswordChanged, cancellationToken);

            return await IssueTokensAsync(user, cancellationToken);
        }

        public async Task LogoutAsync(int userId, int? sessionId, CancellationToken cancellationToken = default)
        {
            if (sessionId.HasValue)
            {
                // 只吊销当前设备的会话，其他设备不受影响
                var session = await _context.UserRefreshToken
                    .FirstOrDefaultAsync(s => s.Id == sessionId.Value && s.UserId == userId && s.RevokedAt == null, cancellationToken);

                if (session is not null)
                {
                    session.RevokedAt = DateTime.UtcNow;
                    session.RevokedReason = UserRefreshToken.ReasonLogout;
                    await _context.SaveChangesAsync(cancellationToken);
                }

                return;
            }

            // 无法识别会话（旧令牌无 sid）时退化为吊销全部会话
            await RevokeAllSessionsAsync(userId, UserRefreshToken.ReasonLogout, cancellationToken);
        }

        /// <summary>
        /// 吊销指定用户的全部有效会话
        /// </summary>
        private async Task RevokeAllSessionsAsync(int userId, string reason, CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;
            var sessions = await _context.UserRefreshToken
                .Where(s => s.UserId == userId && s.RevokedAt == null)
                .ToListAsync(cancellationToken);

            foreach (var session in sessions)
            {
                session.RevokedAt = now;
                session.RevokedReason = reason;
            }

            await _context.SaveChangesAsync(cancellationToken);
        }

        /// <summary>
        /// 创建新会话并签发访问令牌（accessToken 携带会话 ID）
        /// </summary>
        private async Task<TokenVO> IssueTokensAsync(User user, CancellationToken cancellationToken)
        {
            var now = DateTime.UtcNow;
            var refreshToken = _tokenService.CreateRefreshToken();

            var session = new UserRefreshToken
            {
                UserId = user.Id,
                TokenHash = _tokenService.HashRefreshToken(refreshToken),
                CreatedAt = now,
                ExpiresAt = now.Add(_tokenService.RefreshTokenLifetime)
            };

            _context.UserRefreshToken.Add(session);
            await _context.SaveChangesAsync(cancellationToken);

            var accessToken = _tokenService.CreateAccessToken(user, session.Id);

            return new TokenVO
            {
                AccessToken = accessToken.Token,
                RefreshToken = refreshToken,
                ExpiresAt = accessToken.ExpiresAt,
                ExpiresIn = (int)Math.Max(0, (accessToken.ExpiresAt - now).TotalSeconds)
            };
        }
    }
}