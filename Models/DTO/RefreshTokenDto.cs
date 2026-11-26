using System.ComponentModel.DataAnnotations;

namespace DemoApi.Models.DTO
{
    /// <summary>
    /// 刷新令牌请求参数
    /// </summary>
    public class RefreshTokenDto
    {
        /// <summary>
        /// 登录时返回的刷新令牌
        /// </summary>
        [Required(ErrorMessage = "刷新令牌不能为空")]
        public string RefreshToken { get; set; } = string.Empty;
    }
}
