using DemoApi.Models.Common;

namespace DemoApi.Models.DTO
{
    /// <summary>
    /// 用户分页查询参数（分页字段来自 BasePageQueryDto）
    /// </summary>
    public class UserQueryDto : BasePageQueryDto
    {
        /// <summary>
        /// 关键字，按用户名、姓名或邮箱模糊匹配
        /// </summary>
        public string? Keyword { get; set; }
    }
}
