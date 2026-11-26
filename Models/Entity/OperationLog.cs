namespace DemoApi.Models.Entity
{
    /// <summary>
    /// 操作日志：由 AppDbContext.SaveChanges 自动捕获业务实体的增删改与恢复，
    /// 记录操作人、前后值（敏感字段脱敏）、TraceId 与来源 IP，业务代码零侵入。
    /// 日志本身只增不改，不参与软删除与审计
    /// </summary>
    public class OperationLog
    {
        /// <summary>操作类型：新增</summary>
        public const string ActionCreate = "Create";

        /// <summary>操作类型：更新</summary>
        public const string ActionUpdate = "Update";

        /// <summary>操作类型：软删除</summary>
        public const string ActionDelete = "Delete";

        /// <summary>操作类型：恢复</summary>
        public const string ActionRestore = "Restore";

        /// <summary>
        /// 主键（日志量可能较大，使用 long）
        /// </summary>
        public long Id { get; set; }

        /// <summary>
        /// 请求追踪 ID，与响应体 traceId / 请求日志对应；后台任务无请求上下文时为空
        /// </summary>
        public string? TraceId { get; set; }

        /// <summary>
        /// 操作人 ID，匿名/系统操作时为空
        /// </summary>
        public int? UserId { get; set; }

        /// <summary>
        /// 操作人用户名（冗余存储，用户改名/删除后日志仍可读）
        /// </summary>
        public string? UserName { get; set; }

        /// <summary>
        /// 操作类型（Action* 常量）
        /// </summary>
        public string Action { get; set; } = string.Empty;

        /// <summary>
        /// 实体类型名（如 User）
        /// </summary>
        public string EntityType { get; set; } = string.Empty;

        /// <summary>
        /// 实体主键值（字符串形式）
        /// </summary>
        public string EntityId { get; set; } = string.Empty;

        /// <summary>
        /// 变更明细 JSON：{"字段":{"old":旧值,"new":新值}}；新增只有 new；删除/恢复无明细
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