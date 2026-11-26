using DemoApi.Models.Common;
using DemoApi.Models.DTO;
using DemoApi.Models.VO;
using DemoApi.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DemoApi.Controllers
{
    /// <summary>
    /// 操作日志查询（仅管理员）：日志由框架在 SaveChanges 时自动记录，
    /// 支持按实体、操作人、动作与时间范围追溯"谁在什么时候改了什么"
    /// </summary>
    [ApiController]
    [Authorize(Roles = Roles.Admin)]
    [Route("api/[controller]")]
    [ApiExplorerSettings(GroupName = "logs")]
    public class OperationLogsController : ControllerBase
    {
        private readonly IOperationLogService _operationLogService;

        public OperationLogsController(IOperationLogService operationLogService)
        {
            _operationLogService = operationLogService;
        }

        /// <summary>
        /// 分页查询操作日志（按时间倒序）
        /// </summary>
        /// <param name="query">筛选与分页参数</param>
        /// <param name="cancellationToken">请求取消令牌</param>
        [HttpGet]
        public async Task<ApiResponse<PagedResult<OperationLogVO>>> GetPaged([FromQuery] OperationLogQueryDto query, CancellationToken cancellationToken)
        {
            return ApiResponse.Ok(await _operationLogService.GetPagedAsync(query, cancellationToken));
        }
    }
}