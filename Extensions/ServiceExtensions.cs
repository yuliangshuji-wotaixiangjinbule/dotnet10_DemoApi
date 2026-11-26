using DemoApi.Filters;
using DemoApi.Models.Common;
using DemoApi.Models.Entity;
using DemoApi.Models.Mapping;
using DemoApi.Services;
using DemoApi.Services.Impl;
using Mapster;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace DemoApi.Extensions
{
    public static class ServiceExtensions
    {
        /// <summary>
        /// 默认跨域策略名称
        /// </summary>
        public const string DefaultCorsPolicy = "DefaultCors";

        /// <summary>
        /// 注册所有业务服务
        /// </summary>
        public static IServiceCollection AddServices(this IServiceCollection services)
        {
            // 注册全局对象映射配置，实体与 DTO / VO 的转换由 Mapster 完成
            TypeAdapterConfig.GlobalSettings.Apply(new MappingConfig());

            // 当前用户上下文：从 HttpContext.User 的 JWT Claims 读取登录用户
            services.AddHttpContextAccessor();
            services.AddScoped<ICurrentUserService, CurrentUserService>();

            // 密码哈希（PBKDF2）
            services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

            // 令牌与认证
            services.AddScoped<ITokenService, TokenService>();
            services.AddScoped<IAuthService, AuthService>();

            services.AddScoped<IUserService, UserService>();

            return services;
        }

        /// <summary>
        /// 注册所有过滤器
        /// </summary>
        public static IServiceCollection AddFilters(this IServiceCollection services)
        {
            // 通过类型注册到管道时需要能从容器中解析，因此必须显式注册
            services.AddScoped<GlobalExceptionFilter>();

            return services;
        }

        /// <summary>
        /// 注册控制器（全局过滤器 + 模型校验失败的统一响应格式）
        /// </summary>
        public static IMvcBuilder AddControllersWithFilters(this IServiceCollection services)
        {
            services.Configure<ApiBehaviorOptions>(options =>
            {
                // [ApiController] 触发的模型校验失败默认返回 ProblemDetails，
                // 这里改为与业务接口一致的 ApiResponse 格式
                options.InvalidModelStateResponseFactory = context =>
                {
                    var errors = context.ModelState
                        .Where(entry => entry.Value?.Errors.Count > 0)
                        .ToDictionary(
                            entry => entry.Key,
                            entry => entry.Value!.Errors
                                .Select(error => string.IsNullOrWhiteSpace(error.ErrorMessage)
                                    ? "参数格式不正确"
                                    : error.ErrorMessage)
                                .ToArray());

                    var response = ApiResponse.Error("请求参数校验失败", errors);
                    return new BadRequestObjectResult(response);
                };
            });

            return services.AddControllers(options =>
            {
                options.Filters.Add<GlobalExceptionFilter>();
            });
        }

        /// <summary>
        /// 注册跨域策略：配置了来源则按白名单放行，未配置时允许任意来源（方便本地前后端联调）
        /// </summary>
        public static IServiceCollection AddCorsPolicies(this IServiceCollection services, IConfiguration configuration)
        {
            var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();

            services.AddCors(options =>
            {
                options.AddPolicy(DefaultCorsPolicy, policy =>
                {
                    if (allowedOrigins is { Length: > 0 })
                    {
                        policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod();
                    }
                    else
                    {
                        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
                    }
                });
            });

            return services;
        }
    }
}
