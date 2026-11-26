using System.ComponentModel.DataAnnotations;

namespace DemoApi.Models.DTO
{
    /// <summary>
    /// 管理员设置用户角色的请求参数
    /// </summary>
    public class SetUserRoleDto
    {
        /// <summary>
        /// 目标角色：Admin-管理员，User-普通用户
        /// </summary>
        [Required(ErrorMessage = "角色不能为空")]
        [RegularExpression("^(Admin|User)$", ErrorMessage = "角色只能为 Admin 或 User")]
        public string Role { get; set; } = string.Empty;
    }
}