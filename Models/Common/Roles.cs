namespace DemoApi.Models.Common
{
    /// <summary>
    /// 系统角色常量：与 JWT 的 role claim、[Authorize(Roles = ...)] 保持一致
    /// </summary>
    public static class Roles
    {
        /// <summary>
        /// 管理员：可管理用户（CRUD、设置角色、重置密码）
        /// </summary>
        public const string Admin = "Admin";

        /// <summary>
        /// 普通用户（默认角色）
        /// </summary>
        public const string User = "User";
    }
}