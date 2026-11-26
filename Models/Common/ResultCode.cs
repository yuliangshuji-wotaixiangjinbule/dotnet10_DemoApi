namespace DemoApi.Models.Common
{
    /// <summary>
    /// 业务状态码枚举（取值与 HTTP 状态码保持一致）
    /// </summary>
    public enum ResultCode
    {
        /// <summary>操作成功</summary>
        Success = 200,

        /// <summary>请求参数错误</summary>
        BadRequest = 400,

        /// <summary>未授权</summary>
        Unauthorized = 401,

        /// <summary>禁止访问</summary>
        Forbidden = 403,

        /// <summary>资源不存在</summary>
        NotFound = 404,

        /// <summary>请求方法不允许</summary>
        MethodNotAllowed = 405,

        /// <summary>数据冲突（并发修改、唯一字段重复）</summary>
        Conflict = 409,

        /// <summary>业务逻辑错误（如重复提交、库存不足等）</summary>
        BusinessError = 422,

        /// <summary>请求过于频繁</summary>
        TooManyRequests = 429,

        /// <summary>服务器内部错误</summary>
        InternalServerError = 500,

        /// <summary>服务不可用</summary>
        ServiceUnavailable = 503
    }
}
