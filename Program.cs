using DemoApi.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;
using MySqlConnector;
using System.Reflection;

namespace DemoApi
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddControllers();
            // 添加 Swagger 生成服务
            builder.Services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("User", new OpenApiInfo { Title = "用户模块", Version = "v1" });
                c.SwaggerDoc("Product", new OpenApiInfo { Title = "产品模块", Version = "v1" });

                // 加载项目的 XML 注释文件
                var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
                var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
                c.IncludeXmlComments(xmlPath);
            });

            //连接MySQL
            // dapper使用
            builder.Services.AddTransient<MySqlConnection>(_ =>
    new MySqlConnection(builder.Configuration.GetConnectionString("MySQLConnection1")));
            //EFcore使用
            builder.Services.AddDbContext<AppDbContext>(options =>
            {
                options.UseMySql(
                    builder.Configuration.GetConnectionString("MySQLConnection1"),
                    new MySqlServerVersion(new Version(8, 0, 44))
                    );
            });

            builder.Services.AddServices();
            builder.Services.AddFilters();
            builder.Services.AddControllersWithFilters();

            var app = builder.Build();

            if (app.Environment.IsDevelopment())
            {
                // 启用 Swagger 中间件
                app.UseSwagger();
                app.UseSwaggerUI(c =>
                {
                    c.SwaggerEndpoint("/swagger/User/swagger.json", "用户模块");
                    c.SwaggerEndpoint("/swagger/Product/swagger.json", "产品模块");
                });
            }

            app.UseHttpsRedirection();
            app.UseAuthorization();
            app.MapControllers();
            app.Lifetime.ApplicationStarted.Register(() =>
            {
                // 为每个监听的地址都添加上 /swagger 路径
                var swaggerUrls = app.Urls.Select(url => $"{url.TrimEnd('/')}/swagger");
                var message = string.Join(", ", swaggerUrls);
                Console.WriteLine($" Swagger 文档地址: {message}");
            });
            app.Run();
        }
    }
}