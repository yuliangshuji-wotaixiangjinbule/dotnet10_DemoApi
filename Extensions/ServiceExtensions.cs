using DemoApi.Filters;
using DemoApi.Services;
using DemoApi.Services.Impl;

namespace DemoApi.Extensions
{
    public static class ServiceExtensions
    {
        /// <summary>
        /// 注册所有服务
        /// </summary>
        /// <param name="services"></param>
        /// <returns></returns>
        public static IServiceCollection AddServices(this IServiceCollection services)
        {
            // 在这里集中注册所有服务
            services.AddScoped<IUserService, UserService>();

            return services;
        }

        /// <summary>
        /// 注册所有过滤器
        /// </summary>
        /// <param name="services"></param>
        /// <returns></returns>
        public static IServiceCollection AddFilters(this IServiceCollection services)
        {
            services.AddScoped<GlobalExceptionFilter>();


            return services;
        }

        /// <summary>
        /// 注册控制器（包含过滤器）
        /// </summary>
        /// <param name="services"></param>
        /// <returns></returns>
        public static IMvcBuilder AddControllersWithFilters(this IServiceCollection services)
        {
            return services.AddControllers(options =>
            {
                options.Filters.Add<GlobalExceptionFilter>();

            });
        }

    }
}
