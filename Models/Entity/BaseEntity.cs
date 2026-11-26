namespace DemoApi.Models.Entity
{
    /// <summary>
    /// 实体基类：所有业务实体统一继承，公共字段在 AppDbContext 中集中配置
    /// </summary>
    public abstract class BaseEntity
    {
        /// <summary>
        /// 主键
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// 是否已删除（软删除标记）
        /// </summary>
        public bool IsDeleted { get; set; }

        /// <summary>
        /// 创建时间（UTC），由 AppDbContext.SaveChanges 统一维护
        /// </summary>
        public DateTime? CreateTime { get; set; }

        /// <summary>
        /// 更新时间（UTC），由 AppDbContext.SaveChanges 统一维护
        /// </summary>
        public DateTime? UpdateTime { get; set; }

        /// <summary>
        /// 创建人 ID（取自当前登录用户，匿名请求时为空）
        /// </summary>
        public int? CreateBy { get; set; }

        /// <summary>
        /// 最后更新人 ID（取自当前登录用户，匿名请求时为空）
        /// </summary>
        public int? UpdateBy { get; set; }

        /// <summary>
        /// 软删除时间（UTC），删除时自动写入，恢复时清空
        /// </summary>
        public DateTime? DeleteTime { get; set; }

        /// <summary>
        /// 软删除操作人 ID，删除时自动写入，恢复时清空
        /// </summary>
        public int? DeleteBy { get; set; }

        /// <summary>
        /// 乐观并发版本号：每次更新自动 +1，
        /// 更新时回传查询到的版本号可检测"读取后已被他人修改"的冲突（409）
        /// </summary>
        public uint Version { get; set; }
    }
}
