namespace DemoApi.Models.Entity
{
    /// <summary>
    /// 刷新令牌会话：一次登录/刷新产生一条记录，支持多设备并存与按会话吊销。
    /// 只保存令牌哈希；轮换时旧记录标记 RevokedAt 而不是删除，用于重放检测
    /// </summary>
    public class UserRefreshToken
    {
        /// <summary>吊销原因：刷新轮换（此原因的令牌再次出现视为重放攻击）</summary>
        public const string ReasonRotated = "Rotated";

        /// <summary>吊销原因：主动退出登录</summary>
        public const string ReasonLogout = "Logout";

        /// <summary>吊销原因：修改密码</summary>
        public const string ReasonPasswordChanged = "PasswordChanged";

        /// <summary>吊销原因：管理员重置密码</summary>
        public const string ReasonPasswordReset = "PasswordReset";

        /// <summary>吊销原因：检测到令牌重放，连带吊销</summary>
        public const string ReasonReplay = "Replay";

        /// <summary>
        /// 会话 ID（同时作为 accessToken 的 sid claim）
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// 所属用户 ID
        /// </summary>
        public int UserId { get; set; }

        /// <summary>
        /// 刷新令牌哈希（SHA256），不保存原始令牌
        /// </summary>
        public string TokenHash { get; set; } = string.Empty;

        /// <summary>
        /// 创建时间（UTC）
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// 过期时间（UTC）
        /// </summary>
        public DateTime ExpiresAt { get; set; }

        /// <summary>
        /// 吊销时间（UTC）：轮换、退出、改密、重置密码时写入；为空表示会话有效
        /// </summary>
        public DateTime? RevokedAt { get; set; }

        /// <summary>
        /// 吊销原因（Reason* 常量）：只有"轮换"吊销的令牌再次出现才触发重放保护
        /// </summary>
        public string? RevokedReason { get; set; }
    }
}