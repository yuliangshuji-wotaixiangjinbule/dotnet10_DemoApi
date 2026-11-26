using DemoApi.Models.Common;
using DemoApi.Models.DTO;
using DemoApi.Models.VO;
using DemoApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DemoApi.Controllers
{
    /// <summary>
    /// 用户管理 API 控制器：标准 CRUD 接口由 BaseController 提供。
    /// 用户管理属于管理操作，整个控制器仅限管理员访问
    /// </summary>
    [Authorize(Roles = Roles.Admin)]
    [ApiExplorerSettings(GroupName = "users")]
    public class UsersController : BaseController<IUserService, UserVO, UserCreateDto, UserUpdateDto, UserQueryDto>
    {
        public UsersController(IUserService service) : base(service)
        {
        }

        /// <summary>
        /// 设置用户角色（Admin / User），不允许把最后一个管理员降级
        /// </summary>
        /// <param name="id">目标用户 ID</param>
        /// <param name="dto">目标角色</param>
        /// <param name="cancellationToken">请求取消令牌</param>
        [HttpPut("{id:int}/role")]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        public async Task<ApiResponse<UserVO>> SetRole(int id, [FromBody] SetUserRoleDto dto, CancellationToken cancellationToken)
        {
            return ApiResponse.Ok(await Service.SetRoleAsync(id, dto, cancellationToken), "角色设置成功");
        }

        /// <summary>
        /// 重置指定用户密码（无需原密码），重置后该用户需重新登录
        /// </summary>
        /// <param name="id">目标用户 ID</param>
        /// <param name="dto">新密码</param>
        /// <param name="cancellationToken">请求取消令牌</param>
        [HttpPut("{id:int}/password")]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        public async Task<ApiResponse> ResetPassword(int id, [FromBody] ResetPasswordDto dto, CancellationToken cancellationToken)
        {
            await Service.ResetPasswordAsync(id, dto, cancellationToken);
            return ApiResponse.Ok("密码重置成功，该用户需重新登录");
        }
    }
}