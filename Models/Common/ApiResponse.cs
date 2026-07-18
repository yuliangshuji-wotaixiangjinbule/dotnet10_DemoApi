using DemoApi.Models.Common;

namespace DemoApi.Common
{
    public class ApiResponse
    {
        public int Code { get; set; }
        public string Message { get; set; } = string.Empty;
        public bool Success => Code == (int)ResultCode.Success;

        // ========== 无数据方法 ==========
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

        public static ApiResponse NotFound(string message = "资源不存在")
        {
            return new ApiResponse
            {
                Code = (int)ResultCode.NotFound,
                Message = message
            };
        }

        public static ApiResponse InternalError(string message = "服务器内部错误，请稍后重试")
        {
            return new ApiResponse
            {
                Code = (int)ResultCode.InternalServerError,
                Message = message
            };
        }

        public static ApiResponse Unauthorized(string message = "请先登录")
        {
            return new ApiResponse
            {
                Code = (int)ResultCode.Unauthorized,
                Message = message
            };
        }

        public static ApiResponse Forbidden(string message = "权限不足")
        {
            return new ApiResponse
            {
                Code = (int)ResultCode.Forbidden,
                Message = message
            };
        }


        public static ApiResponse<T> Ok<T>(T data, string message = "操作成功")
        {
            return new ApiResponse<T>
            {
                Code = (int)ResultCode.Success,
                Message = message,
                Data = data
            };
        }

        public static ApiResponse<T> Error<T>(T data, string message, ResultCode code = ResultCode.BadRequest)
        {
            return new ApiResponse<T>
            {
                Code = (int)code,
                Message = message,
                Data = data
            };
        }
    }

    // ========== 泛型类==========
    public class ApiResponse<T> : ApiResponse
    {
        public T? Data { get; set; }
    }
}