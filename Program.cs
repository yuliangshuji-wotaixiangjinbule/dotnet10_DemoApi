namespace DemoApi
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddControllers();
            // 添加 Swagger 生成服务
            builder.Services.AddSwaggerGen();

            var app = builder.Build();

            if (app.Environment.IsDevelopment())
            {
                // 启用 Swagger 中间件
                app.UseSwagger();
                app.UseSwaggerUI();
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