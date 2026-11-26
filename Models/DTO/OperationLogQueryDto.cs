using System.ComponentModel.DataAnnotations;
using DemoApi.Models.Common;

namespace DemoApi.Models.DTO
{
    /// <summary>
    /// 操作日志分页查询参数
    /// </summary>
    public class OperationLogQueryDto : BasePageQueryDto
    {
        /// <summary>
        /// 实体类型名（如 User），精确匹配
        /// </summary>
        [StringLength(100)]
        public string? EntityType { get; set; }

        /// <summary>
        /// 实体主键值，精确匹配（配合 EntityType 定位某条数据的全部操作）
        /// </summary>
        [StringLength(50)]
        public string? EntityId { get; set; }

        /// <summary>
        /// 操作人 ID
        /// </summary>
        public int? UserId { get; set; }

        /// <summary>
        /// 操作类型：Create / Update / Delete / Restore
        /// </summary>
        [RegularExpression("^(Create|Update|Delete|Restore)$", ErrorMessage = "操作类型只能为 Create、Update、Delete、Restore")]
        public string? Action { get; set; }

        /// <summary>
        /// 起始时间（UTC，含）
        /// </summary>
        public DateTime? StartTime { get; set; }

        /// <summary>
        /// 截止时间（UTC，含）
        /// </summary>
        public DateTime? EndTime { get; set; }
    }
}