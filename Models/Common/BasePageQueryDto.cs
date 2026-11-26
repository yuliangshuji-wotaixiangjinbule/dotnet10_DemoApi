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

        /// <summary>
        /// 排序字段（选填，必须在服务声明的白名单内，默认按 Id 倒序）
        /// </summary>
        [StringLength(50, ErrorMessage = "排序字段名过长")]
        public string? SortField { get; set; }

        /// <summary>
        /// 排序方向：asc-升序，desc-降序（默认）
        /// </summary>
        [RegularExpression("^(asc|desc)$", ErrorMessage = "排序方向只能为 asc 或 desc")]
        public string? SortOrder { get; set; }
    }
}
