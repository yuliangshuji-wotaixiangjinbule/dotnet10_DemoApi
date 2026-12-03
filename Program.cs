using DemoApi;
using DemoApi.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using Serilog;
using System.Reflection;

namespace DemoApi
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Serilog 结构化日志：控制台 + 按天滚动文件，配置见 appsettings 的 Serilog 节点
            builder.Host.UseSerilog((context, services, configuration) => configuration
                .ReadFrom.Configuration(context.Configuration)
                .ReadFrom.Services(services)
                .Enrich.FromLogContext());

            // Swagger：按模块拆分文档。新增控制器时需在此登记文档，并在控制器上标注 [ApiExplorerSettings(GroupName = "...")]
            builder.Services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc("auth", new OpenApiInfo
                {
                    Title = "DemoApi 认证模块",
                    Version = "v1",
                    Description = "注册、登录、刷新令牌、修改密码、退出登录与当前用户信息"
                });

                options.SwaggerDoc("users", new OpenApiInfo
                {
                    Title = "DemoApi 用户模块",
                    Version = "v1",
                    Description = "用户管理 CRUD、角色设置与密码重置"
                });

                options.SwaggerDoc("logs", new OpenApiInfo
                {
                    Title = "DemoApi 日志模块",
                    Version = "v1",
                    Description = "操作日志查询：谁在什么时候对哪条数据做了什么（含变更前后值）"
                });

                // 加载项目的 XML 注释文件
                var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
                var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
                options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);

                // Swagger 安全方案：在 UI 中填入登录返回的 accessToken 即可调试受保护接口
                options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "填入登录接口返回的 accessToken，无需手动添加 Bearer 前缀"
                });
                options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("Bearer", document, null)] = []
                });
            });

            // 数据库连接：开发环境从 user-secrets 读取，生产用环境变量 ConnectionStrings__MySQLConnection1
            var connectionString = builder.Configuration.GetConnectionString("MySQLConnection1");

            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("未配置数据库连接字符串 MySQLConnection1（开发环境用 user-secrets，生产用环境变量）");
            }

            builder.Services.AddDbContext<AppDbContext>(options =>
                options.UseMySql(
                    connectionString,
                    ServerVersion.AutoDetect(connectionString),
                    mySqlOptions => mySqlOptions.EnableRetryOnFailure()));

            builder.Services.AddServices();
            builder.Services.AddFilters();
            builder.Services.AddControllersWithFilters();
            builder.Services.AddCorsPolicies(builder.Configuration);
            builder.Services.AddAuthRateLimiter(builder.Configuration);
            builder.Services.AddJwtAuthentication(builder.Configuration);
            builder.Services.AddDefaultAuthorization();
            // 健康检查包含数据库连通性探测
            builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>();

            var app = builder.Build();

            if (app.Configuration.GetValue("Swagger:Enabled", app.Environment.IsDevelopment()))
            {
                app.UseSwagger();
                app.UseSwaggerUI(options =>
                {
                    options.SwaggerEndpoint("/swagger/auth/swagger.json", "认证模块");
                    options.SwaggerEndpoint("/swagger/users/swagger.json", "用户模块");
                    options.SwaggerEndpoint("/swagger/logs/swagger.json", "日志模块");
                    // 授权信息存入浏览器本地存储：刷新页面、切换模块文档都不丢失，无需反复粘贴令牌
                    options.EnablePersistAuthorization();
                });
            }

            // 启动时自动应用数据库迁移（已有库未记录迁移历史时需先重置一次）
            if (app.Configuration.GetValue<bool>("Database:Migrate"))
            {
                using var scope = app.Services.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                try
                {
                    await dbContext.Database.MigrateAsync();
                }
                catch (Exception ex)
                {
                    app.Logger.LogWarning(ex, "数据库迁移失败，请检查连接字符串、MySQL 服务或迁移历史");
                }
            }

            // 初始化管理员账号（幂等，配置 AdminSeed:Enabled 控制）
            await app.SeedAdminAsync();

            app.UseHttpsRedirection();
            // 每个请求一条结构化日志（方法/路径/状态码/耗时/RequestId）
            app.UseSerilogRequestLogging();
            app.UseCors(ServiceExtensions.DefaultCorsPolicy);
            app.UseRateLimiter();
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapControllers();
            // 健康检查无需登录
            app.MapHealthChecks("/health").AllowAnonymous();

            app.Lifetime.ApplicationStarted.Register(() =>
            {
                var swaggerUrls = app.Urls.Select(url => $"{url.TrimEnd('/')}/swagger");
                Console.WriteLine($" Swagger 文档地址: {string.Join(", ", swaggerUrls)}");
            });

            await app.RunAsync();
        }
    }
}
