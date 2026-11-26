using System.ComponentModel.DataAnnotations;

namespace DemoApi.Models.Common
{
    /// <summary>
    /// 分页查询参数基类，业务查询 DTO 继承后只需补充自己的筛选字段
    /// </summary>
    public class BasePageQueryDto
    {
        /// <summary>
        /// 页码，从 1 开始
        /// </summary>
        [Range(1, int.MaxValue, ErrorMessage = "页码必须大于 0")]
        public int PageIndex { get; set; } = 1;

        /// <summary>
        /// 每页数量
        /// </summary>
        [Range(1, 100, ErrorMessage = "每页数量必须在 1~100 之间")]
        public int PageSize { get; set; } = 10;
    }
}
