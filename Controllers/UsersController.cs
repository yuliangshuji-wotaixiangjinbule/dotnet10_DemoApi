using DemoApi.Common;
using DemoApi.Models.Entity;
using DemoApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace DemoApi.Controllers
{
    /// <summary>
    /// 用户管理 API 控制器
    /// </summary>
    [ApiController]
    [ApiExplorerSettings(GroupName = "User")]
    [Route("api/[controller]")]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;

        public UsersController(IUserService userService)
        {
            _userService = userService;
        }

        /// <summary>
        /// 获取所有未删除的用户列表
        /// </summary>
        /// <returns>所有活跃用户的列表</returns>
        /// <response code="200">返回用户列表</response>
        [HttpGet]
        public async Task<ApiResponse> GetAll()
        {
            IEnumerable<User> users = await _userService.GetAllAsync();
            return ApiResponse.Ok(users);
        }

        /// <summary>
        /// 根据 ID 获取指定用户信息
        /// </summary>
        /// <param name="id">用户唯一标识 ID</param>
        /// <returns>用户对象</returns>
        /// <response code="200">返回请求的用户信息</response>
        /// <response code="404">指定 ID 的用户不存在</response>
        [HttpGet("{id}")]
        public async Task<ApiResponse> GetById(int id)
        {
            User user = await _userService.GetByIdAsync(id);
            if (user == null) return ApiResponse.NotFound();
            return ApiResponse.Ok(user);
        }

        /// <summary>
        /// 创建新用户
        /// </summary>
        /// <param name="user">用户信息</param>
        /// <returns>创建成功的用户对象</returns>
        /// <response code="201">用户创建成功，返回新用户信息</response>
        /// <response code="400">请求参数无效</response>
        [HttpPost]
        public async Task<ApiResponse> Create([FromBody] User user)
        {
            User createdUser = await _userService.CreateAsync(user);
            return ApiResponse.Ok(createdUser);
        }

        /// <summary>
        /// 更新用户信息
        /// </summary>
        /// <param name="id">要更新的用户 ID</param>
        /// <param name="user">更新后的用户信息</param>
        /// <returns>无内容</returns>
        /// <response code="204">更新成功</response>
        /// <response code="400">ID 不匹配</response>
        /// <response code="404">用户不存在</response>
        [HttpPut("{id}")]
        public async Task<ApiResponse> Update(int id, [FromBody] User user)
        {
            if (id != user.Id) return ApiResponse.Error("ID不匹配");
            bool success = await _userService.UpdateAsync(user);
            if (!success) return ApiResponse.NotFound();
            return ApiResponse.InternalError();
        }

        /// <summary>
        /// 软删除用户
        /// </summary>
        /// <param name="id">要删除的用户 ID</param>
        /// <returns>无内容</returns>
        /// <response code="204">删除成功</response>
        /// <response code="404">用户不存在</response>
        [HttpDelete("{id}")]
        public async Task<ApiResponse> Delete(int id)
        {
            bool success = await _userService.DeleteAsync(id);
            if (!success) return ApiResponse.NotFound();
            return ApiResponse.InternalError();
        }
    }
}