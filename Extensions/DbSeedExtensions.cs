using DemoApi.Models.Common;
using DemoApi.Models.Entity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DemoApi.Extensions
{
    /// <summary>
    /// 数据库种子数据：按配置初始化管理员账号（幂等，已存在管理员时跳过）
    /// </summary>
    public static class DbSeedExtensions
    {
        /// <summary>
        /// 初始化管理员：AdminSeed:Enabled 开启且系统中没有管理员时，
        /// 用 AdminSeed:UserName / Password 创建管理员账号。
        /// 生产环境请通过环境变量覆盖默认密码，创建后建议关闭该开关
        /// </summary>
        public static async Task SeedAdminAsync(this WebApplication app)
        {
            var section = app.Configuration.GetSection("AdminSeed");

            if (!section.GetValue<bool>("Enabled"))
            {
                return;
            }

            var userName = section["UserName"]?.Trim();
            var password = section["Password"];

            if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password) || password.Length < 6)
            {
                app.Logger.LogWarning("AdminSeed 已开启但 UserName / Password 未配置或密码少于 6 位，跳过管理员初始化");
                return;
            }

            using var scope = app.Services.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();

            try
            {
                // 已有管理员（含普通用户被提权的情况）则不再创建
                if (await dbContext.User.AnyAsync(u => u.Role == Roles.Admin))
                {
                    return;
                }

                // 用户名被占用（含软删除数据，唯一索引不区分软删除）时跳过并提示
                if (await dbContext.User.IgnoreQueryFilters().AnyAsync(u => u.UserName == userName))
                {
                    app.Logger.LogWarning("管理员用户名 {UserName} 已存在但不是管理员，跳过初始化，请调整 AdminSeed:UserName", userName);
                    return;
                }

                var admin = new User
                {
                    UserName = userName,
                    Name = section["Name"] ?? "系统管理员",
                    Role = Roles.Admin
                };
                admin.PasswordHash = passwordHasher.HashPassword(admin, password);

                dbContext.User.Add(admin);
                await dbContext.SaveChangesAsync();

                app.Logger.LogInformation("已创建初始管理员账号 {UserName}，请尽快修改默认密码", userName);
            }
            catch (Exception ex)
            {
                app.Logger.LogWarning(ex, "初始化管理员失败，请检查数据库连接与迁移状态");
            }
        }
    }
}