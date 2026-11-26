using DemoApi;
using DemoApi.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using System.Reflection;

namespace DemoApi
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Swagger：只保留一个文档，新增控制器无需再改动这里
            builder.Services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "DemoApi CRUD 框架",
                    Version = "v1",
                    Description = "通用 CRUD 后端接口示例"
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

            // 数据库连接
            var connectionString = builder.Configuration.GetConnectionString("MySQLConnection1")
                ?? throw new InvalidOperationException("未配置数据库连接字符串 MySQLConnection1");

            builder.Services.AddDbContext<AppDbContext>(options =>
                options.UseMySql(
                    connectionString,
                    ServerVersion.AutoDetect(connectionString),
                    mySqlOptions => mySqlOptions.EnableRetryOnFailure()));

            builder.Services.AddServices();
            builder.Services.AddFilters();
            builder.Services.AddControllersWithFilters();
            builder.Services.AddCorsPolicies(builder.Configuration);
            builder.Services.AddJwtAuthentication(builder.Configuration);
            builder.Services.AddDefaultAuthorization();
            builder.Services.AddHealthChecks();

            var app = builder.Build();

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI(options =>
                {
                    options.SwaggerEndpoint("/swagger/v1/swagger.json", "DemoApi v1");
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
            app.UseCors(ServiceExtensions.DefaultCorsPolicy);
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
