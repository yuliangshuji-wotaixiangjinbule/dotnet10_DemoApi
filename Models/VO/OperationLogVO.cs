namespace DemoApi.Models.VO
{
    /// <summary>
    /// 操作日志视图对象
    /// </summary>
    public class OperationLogVO
    {
        /// <summary>
        /// 日志 ID
        /// </summary>
        public long Id { get; set; }

        /// <summary>
        /// 请求追踪 ID
        /// </summary>
        public string? TraceId { get; set; }

        /// <summary>
        /// 操作人 ID
        /// </summary>
        public int? UserId { get; set; }

        /// <summary>
        /// 操作人用户名
        /// </summary>
        public string? UserName { get; set; }

        /// <summary>
        /// 操作类型：Create / Update / Delete / Restore
        /// </summary>
        public string Action { get; set; } = string.Empty;

        /// <summary>
        /// 实体类型名
        /// </summary>
        public string EntityType { get; set; } = string.Empty;

        /// <summary>
        /// 实体主键值
        /// </summary>
        public string EntityId { get; set; } = string.Empty;

        /// <summary>
        /// 变更明细 JSON（敏感字段已脱敏）
        /// </summary>
        public string? Changes { get; set; }

        /// <summary>
        /// 来源 IP
        /// </summary>
        public string? Ip { get; set; }

        /// <summary>
        /// 记录时间（UTC）
        /// </summary>
        public DateTime CreatedAt { get; set; }
    }
}