using Microsoft.EntityFrameworkCore;

namespace DemoApi.Services.Impl
{
    /// <summary>
    /// 工作单元实现：同一请求内共享 Scoped AppDbContext，
    /// 通过 EF 执行策略包装事务（兼容 EnableRetryOnFailure 的重试语义），异常自动回滚
    /// </summary>
    public class UnitOfWork : IUnitOfWork
    {
        private readonly AppDbContext _context;

        public UnitOfWork(AppDbContext context)
        {
            _context = context;
        }

        public async Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken = default)
        {
            // 已在事务中（嵌套调用）：直接执行，加入当前事务
            if (_context.Database.CurrentTransaction is not null)
            {
                return await action(cancellationToken);
            }

            // EnableRetryOnFailure 要求用户事务必须通过执行策略执行，重试时整段重放
            var strategy = _context.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
                var result = await action(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                return result;
            });
        }

        public async Task ExecuteAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default)
        {
            await ExecuteAsync<object?>(async ct =>
            {
                await action(ct);
                return null;
            }, cancellationToken);
        }
    }
}