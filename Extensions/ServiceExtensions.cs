using System.Text.Json;
using System.Threading.RateLimiting;
using DemoApi.Filters;
using DemoApi.Models.Common;
using DemoApi.Models.Entity;
using DemoApi.Models.Mapping;
using DemoApi.Services;
using DemoApi.Services.Impl;
using Mapster;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace DemoApi.Extensions
{
    public static class ServiceExtensions
    {
        /// <summary>
        /// 默认跨域策略名称
        /// </summary>
        public const string DefaultCorsPolicy = "DefaultCors";

        /// <summary>
        /// 认证接口限流策略名称（登录/注册/刷新）
        /// </summary>
        public const string AuthRateLimitPolicy = "Auth";

        /// <summary>
        /// 注册所有业务服务：Services.Impl 下的实现类按 I{类名} 约定自动注册为 Scoped，
        /// 新增服务无需再手写注册代码
        /// </summary>
        public static IServiceCollection AddServices(this IServiceCollection services)
        {
            // 注册全局对象映射配置，实体与 DTO / VO 的转换由 Mapster 完成
            TypeAdapterConfig.GlobalSettings.Apply(new MappingConfig());

            // 当前用户上下文依赖 HttpContext
            services.AddHttpContextAccessor();

            // 密码哈希（PBKDF2）
            services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

            // 按约定批量注册：UserService -> IUserService、UnitOfWork -> IUnitOfWork 等
            var implementations = typeof(ServiceExtensions).Assembly.GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract && t.Namespace == "DemoApi.Services.Impl");

            foreach (var implementation in implementations)
            {
                var serviceInterface = implementation.GetInterfaces()
                    .FirstOrDefault(i => i.Name == $"I{implementation.Name}");

                if (serviceInterface is not null)
                {
                    services.AddScoped(serviceInterface, implementation);
                }
            }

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
                    response.TraceId = context.HttpContext.TraceIdentifier;
                    return new BadRequestObjectResult(response);
                };
            });

            return services.AddControllers(options =>
            {
                options.Filters.Add<GlobalExceptionFilter>();
                options.Filters.Add<TraceIdResultFilter>();
            })
            .AddJsonOptions(options =>
            {
                // null 字段统一不输出（含 ApiResponse.Data）；值类型恒序列化，0/false 不丢失
                options.JsonSerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
            });
        }

        /// <summary>
        /// 认证接口限流：按客户端 IP 固定窗口限流，防止登录/注册/刷新被暴力尝试，
        /// 超限返回 429 的统一 ApiResponse。阈值可通过 RateLimiting:Auth 配置覆盖
        /// </summary>
        public static IServiceCollection AddAuthRateLimiter(this IServiceCollection services, IConfiguration configuration)
        {
            var permitLimit = configuration.GetValue("RateLimiting:Auth:PermitLimit", 10);
            var windowSeconds = configuration.GetValue("RateLimiting:Auth:WindowSeconds", 60);
            var jsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web);

            services.AddRateLimiter(options =>
            {
                options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                options.OnRejected = async (context, cancellationToken) =>
                {
                    context.HttpContext.Response.ContentType = "application/json; charset=utf-8";
                    var response = ApiResponse.Error("请求过于频繁，请稍后再试", ResultCode.TooManyRequests);
                    response.TraceId = context.HttpContext.TraceIdentifier;
                    await context.HttpContext.Response.WriteAsync(JsonSerializer.Serialize(response, jsonOptions), cancellationToken);
                };

                options.AddPolicy(AuthRateLimitPolicy, httpContext =>
                    RateLimitPartition.GetFixedWindowLimiter(
                        partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                        factory: _ => new FixedWindowRateLimiterOptions
                        {
                            PermitLimit = permitLimit,
                            Window = TimeSpan.FromSeconds(windowSeconds),
                            QueueLimit = 0
                        }));
            });

            return services;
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
