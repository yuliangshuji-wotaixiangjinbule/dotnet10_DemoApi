using System.Linq.Expressions;
using DemoApi.Models.Entity;
using Microsoft.EntityFrameworkCore;

namespace DemoApi
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> User { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<User>(entity =>
            {
                entity.ToTable("User");

                // 业务字段的表名列名统一在这里维护，实体上不再散落 [Column] 特性
                entity.Property(u => u.Name).HasColumnName("name").HasMaxLength(50);
                entity.Property(u => u.Email).HasColumnName("Email").HasMaxLength(100);
                entity.Property(u => u.Age).HasColumnName("Age");
                entity.Property(u => u.Gender).HasColumnName("Gender");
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

            foreach (var entry in ChangeTracker.Entries<BaseEntity>())
            {
                switch (entry.State)
                {
                    case EntityState.Added:
                        entry.Entity.CreateTime ??= now;
                        entry.Entity.UpdateTime ??= now;
                        break;
                    case EntityState.Modified:
                        entry.Entity.UpdateTime = now;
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
