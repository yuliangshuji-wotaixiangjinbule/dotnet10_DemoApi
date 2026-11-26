namespace DemoApi.Services
{
    /// <summary>
    /// 工作单元：把多个服务调用包进同一个数据库事务，保证跨服务的多次 SaveChanges 原子提交。
    /// 用法：await _unitOfWork.ExecuteAsync(async ct => { await _aService.CreateAsync(...); await _bService.UpdateAsync(...); }, ct);
    /// </summary>
    public interface IUnitOfWork
    {
        /// <summary>
        /// 在事务中执行并返回结果；已处于事务中时直接加入当前事务（不重复开启）
        /// </summary>
        Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken = default);

        /// <summary>
        /// 在事务中执行（无返回值）
        /// </summary>
        Task ExecuteAsync(Func<CancellationToken, Task> action, CancellationToken cancellationToken = default);
    }
}