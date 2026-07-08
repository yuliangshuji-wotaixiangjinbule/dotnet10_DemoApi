using DemoApi.Services;
using DemoApi.Services.Impl;

namespace DemoApi.Extensions
{
    public static class ServiceExtensions
    {
        public static IServiceCollection AddServices(this IServiceCollection services)
        {
            // 在这里集中注册所有服务
            services.AddScoped<IUserService, UserService>();

            return services;
        }

    }
}
