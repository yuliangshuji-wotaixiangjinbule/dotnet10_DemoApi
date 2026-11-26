using System.ComponentModel.DataAnnotations;

namespace DemoApi.Models.DTO
{
    /// <summary>
    /// 管理员重置指定用户密码的请求参数（无需原密码）
    /// </summary>
    public class ResetPasswordDto
    {
        /// <summary>
        /// 新密码
        /// </summary>
        [Required(ErrorMessage = "新密码不能为空")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "新密码长度必须在 6~100 之间")]
        public string NewPassword { get; set; } = string.Empty;
    }
}