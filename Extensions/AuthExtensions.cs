using System.Text;
using System.Text.Json;
using DemoApi.Models.Common;
using DemoApi.Options;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;

namespace DemoApi.Extensions
{
    /// <summary>
    /// 认证与授权注册：JWT 校验、默认全局登录要求、401/403 统一响应
    /// </summary>
    public static class AuthExtensions
    {
        /// <summary>
        /// 与 MVC 默认序列化保持一致（camelCase）
        /// </summary>
        private static readonly JsonSerializerOptions ResponseJsonOptions = new(JsonSerializerDefaults.Web);

        /// <summary>
        /// 注册 JWT 认证：校验签发者、受众、签名与有效期，并把 401/403 转换为统一响应体
        /// </summary>
        public static IServiceCollection AddJwtAuthentication(this IServiceCollection services, IConfiguration configuration)
        {
            var jwtOptions = configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
                ?? throw new InvalidOperationException("未配置 Jwt 节点");

            if (string.IsNullOrWhiteSpace(jwtOptions.SecretKey) || jwtOptions.SecretKey.Length < 32)
            {
                throw new InvalidOperationException("Jwt:SecretKey 未配置或长度不足 32 个字符");
            }

            services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));

            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    // 保留 sub / email / name 原始 claim 名称，避免被默认映射成 .NET ClaimTypes
                    options.MapInboundClaims = false;

                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = jwtOptions.Issuer,
                        ValidateAudience = true,
                        ValidAudience = jwtOptions.Audience,
                        ValidateIssuerSigningKey = true,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SecretKey)),
                        ValidateLifetime = true,
                        ClockSkew = TimeSpan.FromSeconds(30),
                        NameClaimType = "name",
                        RoleClaimType = "role"
                    };

                    options.Events = new JwtBearerEvents
                    {
                        // 未携带令牌 / 令牌无效
                        OnChallenge = async context =>
                        {
                            context.HandleResponse();
                            await WriteApiResponseAsync(context.HttpContext, StatusCodes.Status401Unauthorized, ApiResponse.Unauthorized());
                        },
                        // 已登录但权限不足
                        OnForbidden = async context =>
                        {
                            await WriteApiResponseAsync(context.HttpContext, StatusCodes.Status403Forbidden, ApiResponse.Forbidden());
                        }
                    };
                });

            return services;
        }

        /// <summary>
        /// 默认全局要求登录（DefaultPolicy 兜底），
        /// 匿名接口显式标注 [AllowAnonymous]，新增控制器不会漏加鉴权
        /// </summary>
        public static IServiceCollection AddDefaultAuthorization(this IServiceCollection services)
        {
            services.AddAuthorization(options =>
            {
                options.FallbackPolicy = new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .Build();
            });

            return services;
        }

        /// <summary>
        /// 以统一的 ApiResponse 格式输出 401/403
        /// </summary>
        private static async Task WriteApiResponseAsync(HttpContext httpContext, int statusCode, ApiResponse response)
        {
            if (httpContext.Response.HasStarted)
            {
                return;
            }

            httpContext.Response.StatusCode = statusCode;
            httpContext.Response.ContentType = "application/json; charset=utf-8";
            response.TraceId ??= httpContext.TraceIdentifier;
            await httpContext.Response.WriteAsync(JsonSerializer.Serialize(response, ResponseJsonOptions));
        }
    }
}
