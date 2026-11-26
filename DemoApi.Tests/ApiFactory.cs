using DemoApi;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MySqlConnector;

namespace DemoApi.Tests;

/// <summary>
/// 集成测试工厂：使用独立的 demoapi_tests 数据库（每次运行前删除并重建迁移），
/// 连接串复用主项目 user-secrets / 环境变量，不在代码中保存任何真实密钥
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>
{
    public const string AdminUserName = "admin";
    public const string AdminPassword = "Admin@123456";

    private static readonly IConfiguration SecretConfig = new ConfigurationBuilder()
        .AddUserSecrets(typeof(Program).Assembly, optional: true)
        .AddEnvironmentVariables()
        .Build();

    private static string TestConnectionString
    {
        get
        {
            var source = SecretConfig.GetConnectionString("MySQLConnection1")
                ?? throw new InvalidOperationException("未找到连接串：请先在主项目配置 user-secrets 或环境变量 ConnectionStrings__MySQLConnection1");

            return new MySqlConnectionStringBuilder(source) { Database = "demoapi_tests" }.ConnectionString;
        }
    }

    public ApiFactory()
    {
        // 每次测试运行前重置测试库并应用全部迁移（不触碰开发库 hello_mp）
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseMySql(TestConnectionString, new MySqlServerVersion(new Version(8, 0, 0)))
            .Options;

        using var context = new AppDbContext(options);
        context.Database.EnsureDeleted();
        context.Database.Migrate();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.UseSetting("ConnectionStrings:MySQLConnection1", TestConnectionString);
        builder.UseSetting("Database:Migrate", "true");

        // 种子管理员供测试使用
        builder.UseSetting("AdminSeed:Enabled", "true");
        builder.UseSetting("AdminSeed:UserName", AdminUserName);
        builder.UseSetting("AdminSeed:Password", AdminPassword);

        // 测试中大量登录/刷新，放开限流（限流行为由手工冒烟验证）
        builder.UseSetting("RateLimiting:Auth:PermitLimit", "100000");
        builder.UseSetting("Auth:AllowRegister", "true");

        // JWT 密钥优先取 user-secrets，取不到用仅测试用的占位密钥
        builder.UseSetting("Jwt:SecretKey",
            SecretConfig["Jwt:SecretKey"] is { Length: >= 32 } secret
                ? secret
                : "DemoApi-Integration-Tests-Only-Secret-Key-0123456789");
    }
}