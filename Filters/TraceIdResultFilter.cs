using DemoApi.Models.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace DemoApi.Filters
{
    /// <summary>
    /// 统一为 ApiResponse 响应填充 TraceId（含异常过滤器产生的错误响应），
    /// 与 Serilog 请求日志中的 RequestId 对应，便于按请求排错
    /// </summary>
    public class TraceIdResultFilter : IAsyncResultFilter
    {
        public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
        {
            if (context.Result is ObjectResult { Value: ApiResponse response })
            {
                response.TraceId ??= context.HttpContext.TraceIdentifier;
            }

            await next();
        }
    }
}