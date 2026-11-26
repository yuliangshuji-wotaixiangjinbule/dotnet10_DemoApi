namespace DemoApi.Models.Entity
{
    /// <summary>
    /// 用户表实体（公共字段来自 BaseEntity，表名列名与软删除过滤在 AppDbContext 中统一配置）
    /// </summary>
    public class User : BaseEntity
    {
        /// <summary>
        /// 姓名
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// 年龄
        /// </summary>
        public int Age { get; set; }

        /// <summary>
        /// 邮箱
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// 性别
        /// </summary>
        public int Gender { get; set; }
    }
}
