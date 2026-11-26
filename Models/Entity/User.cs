namespace DemoApi.Models.Entity
{
    using DemoApi.Models.Common;


    /// <summary>
    /// 用户表实体（公共字段来自 BaseEntity，表名列名与软删除过滤在 AppDbContext 中统一配置）
    /// </summary>
    public class User : BaseEntity
    {
        /// <summary>
        /// 用户名（登录账号，唯一）
        /// </summary>
        public string? UserName { get; set; }

        /// <summary>
        /// 姓名
        /// </summary>
        public string? Name { get; set; }

        /// <summary>
        /// 年龄
        /// </summary>
        public int Age { get; set; }

        /// <summary>
        /// 邮箱（选填，仅作联系方式，不作为登录账号）
        /// </summary>
        public string? Email { get; set; }

        /// <summary>
        /// 性别
        /// </summary>
        public int Gender { get; set; }

        /// <summary>
        /// 角色（Admin / User），注册与新增默认为普通用户，只有管理员可调整
        /// </summary>
        public string Role { get; set; } = Roles.User;

        /// <summary>
        /// 密码哈希（PBKDF2），仅用于认证，禁止返回给前端
        /// </summary>
        public string? PasswordHash { get; set; }

        /// <summary>
        /// 刷新令牌哈希（SHA256），不保存原始令牌
        /// </summary>
        public string? RefreshTokenHash { get; set; }

        /// <summary>
        /// 刷新令牌过期时间（UTC）
        /// </summary>
        public DateTime? RefreshTokenExpiresAt { get; set; }
    }
}
