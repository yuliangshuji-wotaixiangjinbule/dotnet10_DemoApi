using System.Linq.Expressions;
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

                // 乐观并发令牌：UPDATE 的 WHERE 会带上读取时的版本号，不匹配则抛 DbUpdateConcurrencyException
                builder.Property(nameof(BaseEntity.Version))!.HasColumnName("Version").IsConcurrencyToken();

                // 全局软删除过滤：所有查询自动排除已删除数据，
                // 需要查询已删除数据时显式调用 IgnoreQueryFilters()
                builder.HasQueryFilter(CreateSoftDeleteFilter(entityType.ClrType));
            }
        }

        /// <summary>
        /// 统一维护审计字段：新增写入创建/更新时间，修改只刷新更新时间
        /// </summary>
        public override int SaveChanges()
        {
            ApplyAuditInfo();
            return base.SaveChanges();
        }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            ApplyAuditInfo();
            return base.SaveChangesAsync(cancellationToken);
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
    }
}
