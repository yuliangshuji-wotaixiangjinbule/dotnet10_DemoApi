using System.ComponentModel.DataAnnotations;

namespace DemoApi.Models.DTO
{
    /// <summary>
    /// 当前登录用户修改自己密码的请求参数
    /// </summary>
    public class ChangePasswordDto
    {
        /// <summary>
        /// 原密码（用于身份确认）
        /// </summary>
        [Required(ErrorMessage = "原密码不能为空")]
        public string OldPassword { get; set; } = string.Empty;

        /// <summary>
        /// 新密码
        /// </summary>
        [Required(ErrorMessage = "新密码不能为空")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "新密码长度必须在 6~100 之间")]
        public string NewPassword { get; set; } = string.Empty;
    }
}