using DemoApi.Models.DTO;
using DemoApi.Models.Entity;
using DemoApi.Models.VO;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static DemoApi.Models.Common.Exceptions.BusinessException;

namespace DemoApi.Services.Impl
{
    /// <summary>
    /// 认证服务实现：密码使用 PBKDF2（PasswordHasher）校验，
    /// 刷新令牌只保存哈希并随每次刷新轮换，便于失效控制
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

            // 需要跟踪实体才能写入刷新令牌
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

            var user = await _context.User.FirstOrDefaultAsync(u => u.RefreshTokenHash == hash, cancellationToken);

            if (user?.RefreshTokenExpiresAt is null || user.RefreshTokenExpiresAt <= DateTime.UtcNow)
            {
                throw new UnauthorizedException("刷新令牌无效或已过期，请重新登录");
            }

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

            // 轮换刷新令牌：旧刷新令牌随之失效，其他设备需要重新登录
            return await IssueTokensAsync(user, cancellationToken);
        }

        public async Task LogoutAsync(int userId, CancellationToken cancellationToken = default)
        {
            var user = await _context.User.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken);

            if (user is null)
            {
                return;
            }

            user.RefreshTokenHash = null;
            user.RefreshTokenExpiresAt = null;
            await _context.SaveChangesAsync(cancellationToken);
        }

        /// <summary>
        /// 签发访问令牌并轮换刷新令牌
        /// </summary>
        private async Task<TokenVO> IssueTokensAsync(User user, CancellationToken cancellationToken)
        {
            var accessToken = _tokenService.CreateAccessToken(user);
            var refreshToken = _tokenService.CreateRefreshToken();

            user.RefreshTokenHash = _tokenService.HashRefreshToken(refreshToken);
            user.RefreshTokenExpiresAt = DateTime.UtcNow.Add(_tokenService.RefreshTokenLifetime);

            await _context.SaveChangesAsync(cancellationToken);

            return new TokenVO
            {
                AccessToken = accessToken.Token,
                RefreshToken = refreshToken,
                ExpiresAt = accessToken.ExpiresAt,
                ExpiresIn = (int)Math.Max(0, (accessToken.ExpiresAt - DateTime.UtcNow).TotalSeconds)
            };
        }
    }
}