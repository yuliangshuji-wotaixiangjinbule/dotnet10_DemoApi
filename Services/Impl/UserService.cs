using DemoApi.Models.DTO;
using DemoApi.Models.Entity;
using DemoApi.Models.VO;
using Microsoft.EntityFrameworkCore;
using static DemoApi.Models.Common.Exceptions.BusinessException;

namespace DemoApi.Services.Impl
{
    /// <summary>
    /// 用户服务：只保留用户特有的筛选与校验逻辑，通用 CRUD 由 BaseService 提供
    /// </summary>
    public class UserService : BaseService<User, UserVO, UserCreateDto, UserUpdateDto, UserQueryDto>, IUserService
    {
        public UserService(AppDbContext context) : base(context)
        {
        }

        protected override string EntityName => "用户";

        /// <summary>
        /// 支持按姓名或邮箱模糊匹配
        /// </summary>
        protected override IQueryable<User> ApplyFilters(IQueryable<User> source, UserQueryDto query)
        {
            if (!string.IsNullOrWhiteSpace(query.Keyword))
            {
                var keyword = query.Keyword.Trim();
                source = source.Where(u => (u.Name != null && u.Name.Contains(keyword)) ||
                                           (u.Email != null && u.Email.Contains(keyword)));
            }

            return source;
        }

        protected override Task ValidateCreateAsync(UserCreateDto dto)
        {
            return EnsureEmailAvailableAsync(dto.Email, null);
        }

        protected override Task ValidateUpdateAsync(User entity, UserUpdateDto dto)
        {
            return EnsureEmailAvailableAsync(dto.Email, entity.Id);
        }

        /// <summary>
        /// 校验邮箱是否已被占用（excludeId 用于更新时排除自身）
        /// </summary>
        private async Task EnsureEmailAvailableAsync(string email, int? excludeId)
        {
            var query = Context.User.Where(u => u.Email == email);

            if (excludeId.HasValue)
            {
                query = query.Where(u => u.Id != excludeId.Value);
            }

            if (await query.AnyAsync())
            {
                throw new BusinessLogicException("该邮箱已被使用");
            }
        }
    }
}
