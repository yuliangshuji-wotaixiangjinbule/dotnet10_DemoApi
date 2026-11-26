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
    }
}
