using DemoApi.Models.Common;
using DemoApi.Models.DTO;
using DemoApi.Models.VO;

namespace DemoApi.Services
{
    /// <summary>
    /// 操作日志查询服务（日志由 AppDbContext 自动写入，此处只读）
    /// </summary>
    public interface IOperationLogService
    {
        /// <summary>
        /// 分页查询操作日志，按时间倒序
        /// </summary>
        Task<PagedResult<OperationLogVO>> GetPagedAsync(OperationLogQueryDto query, CancellationToken cancellationToken = default);
    }
}