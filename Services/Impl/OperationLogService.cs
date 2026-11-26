using DemoApi.Models.Common;
using DemoApi.Models.DTO;
using DemoApi.Models.VO;
using Mapster;
using Microsoft.EntityFrameworkCore;

namespace DemoApi.Services.Impl
{
    /// <summary>
    /// 操作日志查询实现：日志表不参与软删除/审计，不走 BaseService，只读查询
    /// </summary>
    public class OperationLogService : IOperationLogService
    {
        private readonly AppDbContext _context;

        public OperationLogService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<PagedResult<OperationLogVO>> GetPagedAsync(OperationLogQueryDto query, CancellationToken cancellationToken = default)
        {
            var source = _context.OperationLog.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(query.EntityType))
            {
                source = source.Where(l => l.EntityType == query.EntityType);
            }

            if (!string.IsNullOrWhiteSpace(query.EntityId))
            {
                source = source.Where(l => l.EntityId == query.EntityId);
            }

            if (query.UserId.HasValue)
            {
                source = source.Where(l => l.UserId == query.UserId.Value);
            }

            if (!string.IsNullOrWhiteSpace(query.Action))
            {
                source = source.Where(l => l.Action == query.Action);
            }

            if (query.StartTime.HasValue)
            {
                source = source.Where(l => l.CreatedAt >= query.StartTime.Value);
            }

            if (query.EndTime.HasValue)
            {
                source = source.Where(l => l.CreatedAt <= query.EndTime.Value);
            }

            var total = await source.CountAsync(cancellationToken);

            var items = await source
                .OrderByDescending(l => l.Id)
                .Skip((query.PageIndex - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToListAsync(cancellationToken);

            return new PagedResult<OperationLogVO>(
                items.Select(l => l.Adapt<OperationLogVO>()).ToList(),
                total, query.PageIndex, query.PageSize);
        }
    }
}