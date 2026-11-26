using DemoApi.Models.DTO;
using DemoApi.Models.VO;

namespace DemoApi.Services
{
    /// <summary>
    /// 用户服务接口，标准 CRUD 能力来自 IBaseService
    /// </summary>
    public interface IUserService : IBaseService<UserVO, UserCreateDto, UserUpdateDto, UserQueryDto>
    {
        /// <summary>
        /// 设置用户角色（仅管理员调用），不允许把最后一个管理员降级
        /// </summary>
        Task<UserVO> SetRoleAsync(int id, SetUserRoleDto dto, CancellationToken cancellationToken = default);

        /// <summary>
        /// 管理员重置指定用户密码（仅管理员调用），重置后该用户的刷新令牌全部失效
        /// </summary>
        Task ResetPasswordAsync(int id, ResetPasswordDto dto, CancellationToken cancellationToken = default);
    }
}