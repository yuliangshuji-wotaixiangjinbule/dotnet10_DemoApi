using DemoApi.Models.Common;

namespace DemoApi.Services
{
    /// <summary>
    /// 通用 CRUD 服务接口：业务服务继承后即可获得标准的新增、查询、更新、软删除能力
    /// </summary>
    /// <typeparam name="TVo">返回给前端的视图对象</typeparam>
    /// <typeparam name="TCreateDto">创建参数</typeparam>
    /// <typeparam name="TUpdateDto">更新参数</typeparam>
    /// <typeparam name="TQueryDto">分页查询参数</typeparam>
    public interface IBaseService<TVo, TCreateDto, TUpdateDto, TQueryDto>
        where TQueryDto : BasePageQueryDto
    {
        /// <summary>
        /// 分页查询（自动过滤已软删除的数据）
        /// </summary>
        Task<PagedResult<TVo>> GetPagedAsync(TQueryDto query, CancellationToken cancellationToken = default);

        /// <summary>
        /// 根据 ID 查询单条数据，不存在时抛出 NotFoundException
        /// </summary>
        Task<TVo> GetByIdAsync(int id, CancellationToken cancellationToken = default);

        /// <summary>
        /// 新增
        /// </summary>
        Task<TVo> CreateAsync(TCreateDto dto, CancellationToken cancellationToken = default);

        /// <summary>
        /// 更新，数据不存在时抛出 NotFoundException
        /// </summary>
        Task<TVo> UpdateAsync(int id, TUpdateDto dto, CancellationToken cancellationToken = default);

        /// <summary>
        /// 软删除，数据不存在时抛出 NotFoundException
        /// </summary>
        Task DeleteAsync(int id, CancellationToken cancellationToken = default);

        /// <summary>
        /// 批量新增（单次 SaveChanges，全部成功或全部失败）
        /// </summary>
        Task<IReadOnlyList<TVo>> CreateManyAsync(IReadOnlyList<TCreateDto> dtos, CancellationToken cancellationToken = default);

        /// <summary>
        /// 批量软删除，返回实际删除条数（不存在的 ID 自动跳过）
        /// </summary>
        Task<int> DeleteManyAsync(IReadOnlyList<int> ids, CancellationToken cancellationToken = default);

        /// <summary>
        /// 恢复已软删除的数据，未删除或不存在时抛出业务异常
        /// </summary>
        Task RestoreAsync(int id, CancellationToken cancellationToken = default);
    }
}