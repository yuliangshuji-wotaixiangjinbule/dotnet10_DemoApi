using DemoApi.Common;
using DemoApi.Models.Common;
using DemoApi.Models.Common.Exceptions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using static DemoApi.Models.Common.Exceptions.BusinessException;

namespace DemoApi.Filters
{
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
            ApiResponse? response = null;
            int statusCode = 500;

            // 1. 处理自定义业务异常
            switch (exception)
            {
                case ValidationException ex:
                    statusCode = 400;
                    response = ApiResponse.Error(ex.ErrorData, ex.Message, ResultCode.BadRequest);
                    break;

                case NotFoundException ex:
                    statusCode = 404;
                    response = ApiResponse.NotFound(ex.Message);
                    break;

                case UnauthorizedException ex:
                    statusCode = 401;
                    response = ApiResponse.Unauthorized(ex.Message);
                    break;

                case ForbiddenException ex:
                    statusCode = 403;
                    response = ApiResponse.Forbidden(ex.Message);
                    break;

                case BusinessLogicException ex:
                    statusCode = 400;
                    response = ApiResponse.Error(ex.Message, ResultCode.BadRequest);
                    break;

                case BusinessException ex:
                    statusCode = GetHttpStatusCode(ex.Code);
                    response = ApiResponse.Error(ex.ErrorData, ex.Message, ex.Code);
                    break;

                default:
                    // 2. 未预期的异常：记录日志
                    _logger.LogError(exception, "系统异常: {Message}", exception.Message);

                    var errorMsg = _env.IsDevelopment()
                        ? exception.Message  // 开发环境返回详细错误
                        : "服务器内部错误，请稍后重试";  // 生产环境返回友好信息

                    response = ApiResponse.InternalError(errorMsg);
                    statusCode = 500;
                    break;
            }

            context.Result = new ObjectResult(response)
            {
                StatusCode = statusCode
            };
            context.ExceptionHandled = true;
        }

        private int GetHttpStatusCode(ResultCode code)
        {
            return code switch
            {
                ResultCode.Success => 200,
                ResultCode.BadRequest => 400,
                ResultCode.Unauthorized => 401,
                ResultCode.Forbidden => 403,
                ResultCode.NotFound => 404,
                ResultCode.InternalServerError => 500,
                _ => 500
            };
        }

    }
}
