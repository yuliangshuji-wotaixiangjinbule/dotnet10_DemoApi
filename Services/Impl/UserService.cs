using DemoApi.Models.Common;
using DemoApi.Models.DTO;
using DemoApi.Models.Entity;
using DemoApi.Models.VO;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static DemoApi.Models.Common.Exceptions.BusinessException;

namespace DemoApi.Services.Impl
{
    /// <summary>
    /// 用户服务：只保留用户特有的筛选与校验逻辑，通用 CRUD 由 BaseService 提供
    /// </summary>
    public class UserService : BaseService<User, UserVO, UserCreateDto, UserUpdateDto, UserQueryDto>, IUserService
    {
        private readonly IPasswordHasher<User> _passwordHasher;

        public UserService(AppDbContext context, IPasswordHasher<User> passwordHasher) : base(context)
        {
            _passwordHasher = passwordHasher;
        }

        protected override string EntityName => "用户";

        /// <summary>
        /// 用户列表允许的排序字段（含基类的 Id / CreateTime / UpdateTime）
        /// </summary>
        protected override IReadOnlyList<string> AllowedSortFields { get; } =
            new[] { nameof(User.Id), nameof(User.CreateTime), nameof(User.UpdateTime), nameof(User.UserName), nameof(User.Name), nameof(User.Age) };

        /// <summary>
        /// 创建实体时把明文密码转换为哈希，明文不落库；
        /// 角色固定为普通用户，提权只能走管理员的设置角色接口
        /// </summary>
        protected override User CreateEntity(UserCreateDto dto)
        {
            var entity = base.CreateEntity(dto);
            entity.UserName = dto.UserName.Trim();
            entity.Email = NormalizeEmail(dto.Email);
            entity.Role = Roles.User;
            entity.PasswordHash = _passwordHasher.HashPassword(entity, dto.Password);
            return entity;
        }

        /// <summary>
        /// 更新时统一去除首尾空格，空邮箱按 null 存储
        /// </summary>
        protected override void ApplyUpdate(User entity, UserUpdateDto dto)
        {
            base.ApplyUpdate(entity, dto);
            entity.UserName = dto.UserName.Trim();
            entity.Email = NormalizeEmail(dto.Email);
        }

        /// <summary>
        /// 支持按用户名、姓名或邮箱模糊匹配
        /// </summary>
        protected override IQueryable<User> ApplyFilters(IQueryable<User> source, UserQueryDto query)
        {
            if (!string.IsNullOrWhiteSpace(query.Keyword))
            {
                var keyword = query.Keyword.Trim();
                source = source.Where(u => (u.UserName != null && u.UserName.Contains(keyword)) ||
                                           (u.Name != null && u.Name.Contains(keyword)) ||
                                           (u.Email != null && u.Email.Contains(keyword)));
            }

            return source;
        }

        protected override Task ValidateCreateAsync(UserCreateDto dto, CancellationToken cancellationToken)
        {
            return EnsureUserNameAvailableAsync(dto.UserName, null, cancellationToken);
        }

        protected override Task ValidateUpdateAsync(User entity, UserUpdateDto dto, CancellationToken cancellationToken)
        {
            return EnsureUserNameAvailableAsync(dto.UserName, entity.Id, cancellationToken);
        }

        /// <summary>
        /// 删除前校验（单个/批量共用）：不允许把管理员删光，避免系统失去管理能力
        /// </summary>
        protected override async Task ValidateDeleteAsync(IReadOnlyList<User> entities, CancellationToken cancellationToken)
        {
            var adminIds = entities.Where(u => u.Role == Roles.Admin).Select(u => u.Id).ToList();

            if (adminIds.Count == 0)
            {
                return;
            }

            var hasOtherAdmin = await Context.User
                .AnyAsync(u => u.Role == Roles.Admin && !adminIds.Contains(u.Id), cancellationToken);

            if (!hasOtherAdmin)
            {
                throw new BusinessLogicException("不能删除全部管理员，系统至少需要保留一个管理员");
            }
        }

        public async Task<UserVO> SetRoleAsync(int id, SetUserRoleDto dto, CancellationToken cancellationToken = default)
        {
            var entity = await GetTrackedEntityAsync(id, cancellationToken);

            if (entity.Role == dto.Role)
            {
                return ToVo(entity);
            }

            // 管理员降级前必须保证系统里还有其他管理员
            if (entity.Role == Roles.Admin)
            {
                await EnsureNotLastAdminAsync(id, "不能把最后一个管理员降级为普通用户", cancellationToken);
            }

            entity.Role = dto.Role;
            await Context.SaveChangesAsync(cancellationToken);

            return ToVo(entity);
        }

        public async Task ResetPasswordAsync(int id, ResetPasswordDto dto, CancellationToken cancellationToken = default)
        {
            var entity = await GetTrackedEntityAsync(id, cancellationToken);

            entity.PasswordHash = _passwordHasher.HashPassword(entity, dto.NewPassword);

            // 吊销该用户全部刷新令牌会话，强制所有设备重新登录
            var now = DateTime.UtcNow;
            await Context.UserRefreshToken
                .Where(s => s.UserId == id && s.RevokedAt == null)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.RevokedAt, now)
                    .SetProperty(x => x.RevokedReason, UserRefreshToken.ReasonPasswordReset), cancellationToken);

            await Context.SaveChangesAsync(cancellationToken);
        }

        /// <summary>
        /// 校验除指定用户外是否还有其他管理员，没有则抛出业务异常
        /// </summary>
        private async Task EnsureNotLastAdminAsync(int excludeId, string message, CancellationToken cancellationToken)
        {
            var hasOtherAdmin = await Context.User
                .AnyAsync(u => u.Role == Roles.Admin && u.Id != excludeId, cancellationToken);

            if (!hasOtherAdmin)
            {
                throw new BusinessLogicException(message);
            }
        }

        /// <summary>
        /// 校验用户名是否已被占用（excludeId 用于更新时排除自身）
        /// </summary>
        private async Task EnsureUserNameAvailableAsync(string userName, int? excludeId, CancellationToken cancellationToken)
        {
            var normalized = userName.Trim();
            var query = Context.User.Where(u => u.UserName == normalized);

            if (excludeId.HasValue)
            {
                query = query.Where(u => u.Id != excludeId.Value);
            }

            if (await query.AnyAsync(cancellationToken))
            {
                throw new BusinessLogicException("该用户名已被使用");
            }
        }

        /// <summary>
        /// 空字符串统一转为 null，避免出现 "已填写但为空" 的数据
        /// </summary>
        private static string? NormalizeEmail(string? email)
        {
            return string.IsNullOrWhiteSpace(email) ? null : email.Trim();
        }
    }
}