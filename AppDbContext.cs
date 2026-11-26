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

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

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
                entity.Property(u => u.RefreshTokenHash).HasColumnName("Refresh_Token_Hash").HasMaxLength(64);
                entity.Property(u => u.RefreshTokenExpiresAt).HasColumnName("Refresh_Token_Expires_At");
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
