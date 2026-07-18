namespace DemoApi.Models.Common.Exceptions
{
    /// <summary>
    /// 业务异常基类
    /// </summary>
    public abstract class BusinessException : Exception
    {
        /// <summary>
        /// 业务状态码
        /// </summary>
        public ResultCode Code { get; }

        /// <summary>
        /// 额外错误数据
        /// </summary>
        public object? ErrorData { get; }

        protected BusinessException(string message, ResultCode code, object? errorData = null) : base(message)
        {
            Code = code;
            ErrorData = errorData;
        }


        /// <summary>
        /// 参数验证异常（400）
        /// </summary>
        public class ValidationException : BusinessException
        {
            public ValidationException(string message = "参数验证失败", object? errorData = null)
                : base(message, ResultCode.BadRequest, errorData)
            {
            }
        }

        /// <summary>
        /// 资源不存在异常（404）
        /// </summary>
        public class NotFoundException : BusinessException
        {
            public NotFoundException(string message = "资源不存在")
                : base(message, ResultCode.NotFound)
            {
            }
        }

        /// <summary>
        /// 未授权异常（401）
        /// </summary>
        public class UnauthorizedException : BusinessException
        {
            public UnauthorizedException(string message = "请先登录")
                : base(message, ResultCode.Unauthorized)
            {
            }
        }

        /// <summary>
        /// 权限不足异常（403）
        /// </summary>
        public class ForbiddenException : BusinessException
        {
            public ForbiddenException(string message = "权限不足")
                : base(message, ResultCode.Forbidden)
            {
            }
        }


        /// <summary>
        /// 业务逻辑异常（400），如余额不足、库存不足等
        /// </summary>
        public class BusinessLogicException : BusinessException
        {
            public BusinessLogicException(string message, object? errorData = null)
                : base(message, ResultCode.BadRequest, errorData)
            {
            }
        }


        /// <summary>
        /// 系统异常（500），通常不需要手动抛出，由全局异常处理器捕获
        /// </summary>
        public class SystemException : BusinessException
        {
            public SystemException(string message = "服务器内部错误，请稍后重试")
                : base(message, ResultCode.InternalServerError)
            {
            }
        }

    }



}
