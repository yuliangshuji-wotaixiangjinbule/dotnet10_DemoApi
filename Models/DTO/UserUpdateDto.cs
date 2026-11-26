using System.ComponentModel.DataAnnotations;

namespace DemoApi.Models.DTO
{
    /// <summary>
    /// 更新用户的请求参数（ID 由路由提供，不在请求体中传递）
    /// </summary>
    public class UserUpdateDto
    {
        /// <summary>
        /// 姓名
        /// </summary>
        [Required(ErrorMessage = "姓名不能为空")]
        [StringLength(50, ErrorMessage = "姓名长度不能超过 50 个字符")]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// 年龄
        /// </summary>
        [Range(0, 150, ErrorMessage = "年龄必须在 0~150 之间")]
        public int Age { get; set; }

        /// <summary>
        /// 邮箱
        /// </summary>
        [Required(ErrorMessage = "邮箱不能为空")]
        [EmailAddress(ErrorMessage = "邮箱格式不正确")]
        [StringLength(100, ErrorMessage = "邮箱长度不能超过 100 个字符")]
        public string Email { get; set; } = string.Empty;

        /// <summary>
        /// 性别：0-未知，1-男，2-女
        /// </summary>
        [Range(0, 2, ErrorMessage = "性别取值必须为 0、1、2")]
        public int Gender { get; set; }
    }
}
