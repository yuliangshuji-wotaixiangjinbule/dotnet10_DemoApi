using System.Text.Json.Serialization;

namespace DemoApi.Models.Common
{
    /// <summary>
    /// 统一 API 响应体
    /// </summary>
    public class ApiResponse
    {
        /// <summary>
        /// 业务状态码，与 HTTP 状态码保持一致
        /// </summary>
        public int Code { get; set; }

        /// <summary>
        /// 提示信息
        /// </summary>
        public string Message { get; set; } = string.Empty;

        /// <summary>
        /// 是否成功
        /// </summary>
        public bool Success => Code == (int)ResultCode.Success;

        /// <summary>
        /// 请求追踪 ID（与日志中的 RequestId 对应，便于排错），由框架统一填充
        /// </summary>
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? TraceId { get; set; }

        // ========== 无数据 ==========
        public static ApiResponse Ok(string message = "操作成功")
        {
            return new ApiResponse
            {
                Code = (int)ResultCode.Success,
                Message = message
            };
        }

        public static ApiResponse Error(string message, ResultCode code = ResultCode.BadRequest)
        {
            return new ApiResponse
            {
                Code = (int)code,
                Message = message
            };
        }

        // ========== 带数据 ==========
        public static ApiResponse<T> Ok<T>(T data, string message = "操作成功")
        {
            return new ApiResponse<T>
            {
                Code = (int)ResultCode.Success,
                Message = message,
                Data = data
            };
        }

        public static ApiResponse<T> Error<T>(string message, T data, ResultCode code = ResultCode.BadRequest)
        {
            return new ApiResponse<T>
            {
                Code = (int)code,
                Message = message,
                Data = data
            };
        }

        // ========== 常用快捷方法 ==========
        public static ApiResponse Unauthorized(string message = "请先登录")
            => Error(message, ResultCode.Unauthorized);

        public static ApiResponse Forbidden(string message = "权限不足")
            => Error(message, ResultCode.Forbidden);

        public static ApiResponse NotFound(string message = "资源不存在")
            => Error(message, ResultCode.NotFound);

        public static ApiResponse InternalError(string message = "服务器内部错误，请稍后重试")
            => Error(message, ResultCode.InternalServerError);
    }

    /// <summary>
    /// 带业务数据的统一响应体
    /// </summary>
    public class ApiResponse<T> : ApiResponse
    {
        /// <summary>
        /// 业务数据；为 null 时不输出该字段（由 MVC 全局 DefaultIgnoreCondition 控制，
        /// 值类型如 int/bool 恒序列化，避免属性级 WhenWritingNull 对值类型抛异常）
        /// </summary>
        public T? Data { get; set; }
    }
}
