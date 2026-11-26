using System.Linq.Expressions;
using System.Text.Encodings.Web;
using System.Text.Json;
using DemoApi.Models.Common;
using DemoApi.Models.Entity;
using DemoApi.Services;
using Microsoft.EntityFrameworkCore;

namespace DemoApi
{
    public class AppDbContext : DbContext
    {
        private readonly ICurrentUserService? _currentUserService;

        /// <summary>
        /// currentUserService 为可选依赖：设计时迁移（AppDbContextFactory）直接 new 时不注入，
        /// 此时审计人字段保持为空
        /// </summary>
        public AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUserService? currentUserService = null)
            : base(options)
        {
            _currentUserService = currentUserService;
        }

        public DbSet<User> User { get; set; } = null!;

        public DbSet<UserRefreshToken> UserRefreshToken { get; set; } = null!;

        public DbSet<OperationLog> OperationLog { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // 自动发现并注册所有 BaseEntity 子类：新增实体无需再声明 DbSet 属性，
            // 通过 Context.Set<TEntity>() 访问；表名列名默认取类名/属性名，可在下方按需覆盖
            var entityTypes = typeof(AppDbContext).Assembly.GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract && typeof(BaseEntity).IsAssignableFrom(t));

            foreach (var entityType in entityTypes)
            {
                modelBuilder.Entity(entityType);
            }

            modelBuilder.Entity<User>(entity =>
            {
                entity.ToTable("User");

                // 业务字段的表名列名统一在这里维护，实体上不再散落 [Column] 特性
                entity.Property(u => u.UserName).HasColumnName("User_Name").HasMaxLength(50);
                entity.Property(u => u.Name).HasColumnName("name").HasMaxLength(50);
                entity.Property(u => u.Email).HasColumnName("Email").HasMaxLength(100);
                entity.Property(u => u.Age).HasColumnName("Age");
                entity.Property(u => u.Gender).HasColumnName("Gender");

                // 角色：存量数据默认普通用户，取值由业务层（Roles 常量）约束
                entity.Property(u => u.Role).HasColumnName("Role").HasMaxLength(20).IsRequired().HasDefaultValue(Roles.User);

                // 用户名是登录账号，必须唯一（MySQL 唯一索引允许多个 NULL，兼容历史空值数据）
                entity.HasIndex(u => u.UserName).IsUnique().HasDatabaseName("IX_User_User_Name");

                // 认证相关字段
                entity.Property(u => u.PasswordHash).HasColumnName("Password_Hash").HasMaxLength(200);
            });

            // 刷新令牌会话表：一次登录/刷新一条记录，支持多设备与按会话吊销
            modelBuilder.Entity<UserRefreshToken>(entity =>
            {
                entity.ToTable("User_Refresh_Token");
                entity.HasKey(t => t.Id);
                entity.Property(t => t.Id).ValueGeneratedOnAdd();
                entity.Property(t => t.UserId).HasColumnName("User_Id");
                entity.Property(t => t.TokenHash).HasColumnName("Token_Hash").HasMaxLength(64).IsRequired();
                entity.Property(t => t.CreatedAt).HasColumnName("Created_At");
                entity.Property(t => t.ExpiresAt).HasColumnName("Expires_At");
                entity.Property(t => t.RevokedAt).HasColumnName("Revoked_At");
                entity.Property(t => t.RevokedReason).HasColumnName("Revoked_Reason").HasMaxLength(20);

                entity.HasIndex(t => t.TokenHash).IsUnique().HasDatabaseName("IX_User_Refresh_Token_Token_Hash");
                entity.HasIndex(t => t.UserId).HasDatabaseName("IX_User_Refresh_Token_User_Id");

                entity.HasOne<User>().WithMany().HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Cascade);
            });

            // 操作日志表：SaveChanges 自动写入，只增不改
            modelBuilder.Entity<OperationLog>(entity =>
            {
                entity.ToTable("Operation_Log");
                entity.HasKey(l => l.Id);
                entity.Property(l => l.Id).ValueGeneratedOnAdd();
                entity.Property(l => l.TraceId).HasColumnName("Trace_Id").HasMaxLength(64);
                entity.Property(l => l.UserId).HasColumnName("User_Id");
                entity.Property(l => l.UserName).HasColumnName("User_Name").HasMaxLength(50);
                entity.Property(l => l.Action).HasColumnName("Action").HasMaxLength(16).IsRequired();
                entity.Property(l => l.EntityType).HasColumnName("Entity_Type").HasMaxLength(100).IsRequired();
                entity.Property(l => l.EntityId).HasColumnName("Entity_Id").HasMaxLength(50).IsRequired();
                entity.Property(l => l.Changes).HasColumnName("Changes").HasColumnType("text");
                entity.Property(l => l.Ip).HasColumnName("Ip").HasMaxLength(64);
                entity.Property(l => l.CreatedAt).HasColumnName("Created_At");

                entity.HasIndex(l => new { l.EntityType, l.EntityId }).HasDatabaseName("IX_Operation_Log_Entity");
                entity.HasIndex(l => l.CreatedAt).HasDatabaseName("IX_Operation_Log_Created_At");
            });

            // 所有继承 BaseEntity 的实体统一配置主键、软删除列与全局过滤
            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                if (!typeof(BaseEntity).IsAssignableFrom(entityType.ClrType))
                {
                    continue;
                }

                var builder = modelBuilder.Entity(entityType.ClrType);

                builder.HasKey(nameof(BaseEntity.Id));
                builder.Property(nameof(BaseEntity.Id))!.ValueGeneratedOnAdd();
                builder.Property(nameof(BaseEntity.IsDeleted))!.HasColumnName("Is_Deleted");
                builder.Property(nameof(BaseEntity.CreateTime))!.HasColumnName("Create_Time");
                builder.Property(nameof(BaseEntity.UpdateTime))!.HasColumnName("Update_Time");
                builder.Property(nameof(BaseEntity.CreateBy))!.HasColumnName("Create_By");
                builder.Property(nameof(BaseEntity.UpdateBy))!.HasColumnName("Update_By");
                builder.Property(nameof(BaseEntity.DeleteTime))!.HasColumnName("Delete_Time");
                builder.Property(nameof(BaseEntity.DeleteBy))!.HasColumnName("Delete_By");

                // 乐观并发令牌：UPDATE 的 WHERE 会带上读取时的版本号，不匹配则抛 DbUpdateConcurrencyException
                builder.Property(nameof(BaseEntity.Version))!.HasColumnName("Version").IsConcurrencyToken();

                // 全局软删除过滤：所有查询自动排除已删除数据，
                // 需要查询已删除数据时显式调用 IgnoreQueryFilters()
                builder.HasQueryFilter(CreateSoftDeleteFilter(entityType.ClrType));
            }
        }

        /// <summary>
        /// 统一维护审计字段与操作日志：
        /// 保存前捕获变更明细，业务数据落库后写入日志（此时新增实体的自增主键已生成）
        /// </summary>
        public override int SaveChanges()
        {
            ApplyAuditInfo();
            var pendingLogs = CaptureOperationLogs();
            var result = base.SaveChanges();
            AppendOperationLogs(pendingLogs);
            return result;
        }

        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            ApplyAuditInfo();
            var pendingLogs = CaptureOperationLogs();
            var result = await base.SaveChangesAsync(cancellationToken);
            await AppendOperationLogsAsync(pendingLogs, cancellationToken);
            return result;
        }

        private void ApplyAuditInfo()
        {
            var now = DateTime.UtcNow;
            var currentUserId = _currentUserService?.UserId;

            foreach (var entry in ChangeTracker.Entries<BaseEntity>())
            {
                switch (entry.State)
                {
                    case EntityState.Added:
                        entry.Entity.CreateTime ??= now;
                        entry.Entity.UpdateTime ??= now;
                        entry.Entity.CreateBy ??= currentUserId;
                        entry.Entity.UpdateBy ??= currentUserId;
                        break;
                    case EntityState.Modified:
                        entry.Entity.UpdateTime = now;
                        if (currentUserId.HasValue)
                        {
                            entry.Entity.UpdateBy = currentUserId;
                        }

                        // 软删除：记录删除时间/操作人；恢复：清空
                        var wasDeleted = (bool)entry.Property(nameof(BaseEntity.IsDeleted)).OriginalValue!;
                        if (entry.Entity.IsDeleted && !wasDeleted)
                        {
                            entry.Entity.DeleteTime = now;
                            entry.Entity.DeleteBy = currentUserId;
                        }
                        else if (!entry.Entity.IsDeleted && wasDeleted)
                        {
                            entry.Entity.DeleteTime = null;
                            entry.Entity.DeleteBy = null;
                        }

                        // 版本号自增：EF 用原始值做 WHERE 条件、用新值更新，实现乐观并发
                        entry.Entity.Version++;
                        break;
                }
            }
        }

        /// <summary>
        /// 按运行时实体类型动态生成 e => !e.IsDeleted 查询过滤表达式
        /// </summary>
        private static LambdaExpression CreateSoftDeleteFilter(Type entityClrType)
        {
            var parameter = Expression.Parameter(entityClrType, "e");
            var body = Expression.Not(Expression.Property(parameter, nameof(BaseEntity.IsDeleted)));
            return Expression.Lambda(body, parameter);
        }

        // ========== 操作日志自动捕获 ==========

        /// <summary>
        /// 敏感字段：日志中只记录占位符，不落真实值
        /// </summary>
        private static readonly HashSet<string> SensitiveProperties = new() { nameof(Models.Entity.User.PasswordHash) };

        /// <summary>
        /// 审计噪音字段：由框架统一维护，不进入变更明细
        /// </summary>
        private static readonly HashSet<string> ExcludedProperties = new()
        {
            nameof(BaseEntity.Id), nameof(BaseEntity.IsDeleted),
            nameof(BaseEntity.CreateTime), nameof(BaseEntity.UpdateTime),
            nameof(BaseEntity.CreateBy), nameof(BaseEntity.UpdateBy),
            nameof(BaseEntity.DeleteTime), nameof(BaseEntity.DeleteBy),
            nameof(BaseEntity.Version)
        };

        private sealed record PendingOperationLog(BaseEntity Entity, string Action, Dictionary<string, object?> Changes);

        /// <summary>
        /// 变更明细序列化：保留中文等字符可读性（仅入库字符串，API 输出时由外层序列化器再次转义，无注入风险）
        /// </summary>
        private static readonly JsonSerializerOptions ChangesJsonOptions = new()
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };

        /// <summary>
        /// 保存前捕获变更明细（保存后 EF 会重置原始值，必须先取）
        /// </summary>
        private List<PendingOperationLog> CaptureOperationLogs()
        {
            var logs = new List<PendingOperationLog>();

            foreach (var entry in ChangeTracker.Entries<BaseEntity>())
            {
                if (entry.State is not (EntityState.Added or EntityState.Modified))
                {
                    continue;
                }

                var changes = new Dictionary<string, object?>();
                string action;

                if (entry.State == EntityState.Added)
                {
                    action = Models.Entity.OperationLog.ActionCreate;
                    foreach (var property in entry.Properties)
                    {
                        var name = property.Metadata.Name;
                        if (ExcludedProperties.Contains(name))
                        {
                            continue;
                        }
                        changes[name] = new { @new = MaskValue(name, property.CurrentValue) };
                    }
                }
                else
                {
                    var wasDeleted = (bool)entry.Property(nameof(BaseEntity.IsDeleted)).OriginalValue!;
                    action = entry.Entity.IsDeleted && !wasDeleted ? Models.Entity.OperationLog.ActionDelete
                        : !entry.Entity.IsDeleted && wasDeleted ? Models.Entity.OperationLog.ActionRestore
                        : Models.Entity.OperationLog.ActionUpdate;

                    foreach (var property in entry.Properties.Where(p => p.IsModified))
                    {
                        var name = property.Metadata.Name;
                        if (ExcludedProperties.Contains(name))
                        {
                            continue;
                        }
                        changes[name] = new
                        {
                            old = MaskValue(name, property.OriginalValue),
                            @new = MaskValue(name, property.CurrentValue)
                        };
                    }

                    // 普通更新但业务字段无变化（仅审计字段刷新）时不记录
                    if (action == Models.Entity.OperationLog.ActionUpdate && changes.Count == 0)
                    {
                        continue;
                    }
                }

                logs.Add(new PendingOperationLog(entry.Entity, action, changes));
            }

            return logs;
        }

        private static object? MaskValue(string propertyName, object? value)
            => SensitiveProperties.Contains(propertyName) && value is not null ? "[REDACTED]" : value;

        private void AppendOperationLogs(List<PendingOperationLog> pendingLogs)
        {
            if (pendingLogs.Count == 0)
            {
                return;
            }

            AddOperationLogEntries(pendingLogs);
            base.SaveChanges();
        }

        private async Task AppendOperationLogsAsync(List<PendingOperationLog> pendingLogs, CancellationToken cancellationToken)
        {
            if (pendingLogs.Count == 0)
            {
                return;
            }

            AddOperationLogEntries(pendingLogs);
            await base.SaveChangesAsync(cancellationToken);
        }

        private void AddOperationLogEntries(List<PendingOperationLog> pendingLogs)
        {
            var now = DateTime.UtcNow;

            foreach (var log in pendingLogs)
            {
                OperationLog.Add(new OperationLog
                {
                    TraceId = _currentUserService?.TraceId,
                    UserId = _currentUserService?.UserId,
                    UserName = _currentUserService?.UserName,
                    Action = log.Action,
                    EntityType = log.Entity.GetType().Name,
                    EntityId = log.Entity.Id.ToString(),
                    Changes = log.Changes.Count > 0 ? JsonSerializer.Serialize(log.Changes, ChangesJsonOptions) : null,
                    Ip = _currentUserService?.RemoteIp,
                    CreatedAt = now
                });
            }
        }
    }
}
