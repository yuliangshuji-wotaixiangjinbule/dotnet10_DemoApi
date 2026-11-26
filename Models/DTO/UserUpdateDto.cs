using System.ComponentModel.DataAnnotations;
using DemoApi.Models.Common;

namespace DemoApi.Models.DTO
{
    /// <summary>
    /// 更新用户的请求参数（ID 由路由提供，不在请求体中传递）
    /// </summary>
    public class UserUpdateDto : IVersionedUpdateDto
    {
        /// <summary>
        /// 用户名（登录账号，唯一）
        /// </summary>
        [Required(ErrorMessage = "用户名不能为空")]
        [StringLength(50, MinimumLength = 2, ErrorMessage = "用户名长度必须在 2~50 之间")]
        public string UserName { get; set; } = string.Empty;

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
        /// 邮箱（选填，仅作联系方式，不作为登录账号）
        /// </summary>
        [EmailAddress(ErrorMessage = "邮箱格式不正确")]
        [StringLength(100, ErrorMessage = "邮箱长度不能超过 100 个字符")]
        public string? Email { get; set; }

        /// <summary>
        /// 性别：0-未知，1-男，2-女
        /// </summary>
        [Range(0, 2, ErrorMessage = "性别取值必须为 0、1、2")]
        public int Gender { get; set; }

        /// <summary>
        /// 乐观并发版本号（取自查询结果的 version 字段，选填；不一致时返回 409）
        /// </summary>
        public uint? Version { get; set; }
    }
}
