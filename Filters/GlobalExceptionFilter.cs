using DemoApi.Models.Common;
using DemoApi.Models.Common.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace DemoApi.Filters
{
    /// <summary>
    /// 全局异常过滤器：把所有异常统一转换为 ApiResponse，并保证业务码与 HTTP 状态码一致
    /// </summary>
    public class GlobalExceptionFilter : IExceptionFilter
    {
        private readonly ILogger<GlobalExceptionFilter> _logger;
        private readonly IWebHostEnvironment _env;

        public GlobalExceptionFilter(ILogger<GlobalExceptionFilter> logger, IWebHostEnvironment env)
        {
            _logger = logger;
            _env = env;
        }

        public void OnException(ExceptionContext context)
        {
            var exception = context.Exception;
            ApiResponse response;
            int statusCode;

            switch (exception)
            {
                // 所有业务异常（含参数校验、资源不存在、业务逻辑错误等）统一按异常自带的 Code 输出
                case BusinessException businessException:
                    statusCode = ToHttpStatus(businessException.Code);
                    response = ApiResponse.Error(businessException.Message, businessException.ErrorData, businessException.Code);
                    break;

                // 乐观并发冲突：数据在读取后已被他人修改
                case DbUpdateConcurrencyException concurrencyException:
                    _logger.LogWarning(concurrencyException, "并发更新冲突: {Message}", concurrencyException.Message);
                    statusCode = StatusCodes.Status409Conflict;
                    response = ApiResponse.Error("数据已被其他用户修改，请刷新后重试", ResultCode.Conflict);
                    break;

                // 唯一索引冲突（MySQL 1062）：先查后插的竞态由数据库唯一索引兜底
                case DbUpdateException dbUpdateException when dbUpdateException.InnerException is MySqlException { Number: 1062 }:
                    _logger.LogWarning(dbUpdateException, "唯一索引冲突: {Message}", dbUpdateException.Message);
                    statusCode = StatusCodes.Status409Conflict;
                    response = ApiResponse.Error("数据冲突：唯一字段已被占用，请检查后重试", ResultCode.Conflict);
                    break;

                default:
                    _logger.LogError(exception, "未处理的异常: {Message}", exception.Message);
                    statusCode = StatusCodes.Status500InternalServerError;
                    var message = _env.IsDevelopment() ? exception.Message : "服务器内部错误，请稍后重试";
                    response = ApiResponse.InternalError(message);
                    break;
            }

            context.Result = new ObjectResult(response)
            {
                StatusCode = statusCode
            };
            context.ExceptionHandled = true;
        }

        /// <summary>
        /// 枚举取值本身就是 HTTP 状态码，非法值统一按 500 返回
        /// </summary>
        private static int ToHttpStatus(ResultCode code)
        {
            var value = (int)code;
            return value is >= 100 and <= 599 ? value : StatusCodes.Status500InternalServerError;
        }
    }
}
