using System.Linq.Expressions;
using System.Reflection;
using DemoApi.Models.Common;
using DemoApi.Models.Entity;
using Mapster;
using Microsoft.EntityFrameworkCore;
using static DemoApi.Models.Common.Exceptions.BusinessException;

namespace DemoApi.Services.Impl
{
    /// <summary>
    /// 通用 CRUD 服务基类：分页、查询、新增、更新、软删除统一实现，
    /// 实体与 DTO / VO 的映射由 Mapster 自动完成，子类只需按需重写过滤/排序/校验钩子
    /// </summary>
    /// <typeparam name="TEntity">实体类型</typeparam>
    /// <typeparam name="TVo">返回给前端的视图对象</typeparam>
    /// <typeparam name="TCreateDto">创建参数</typeparam>
    /// <typeparam name="TUpdateDto">更新参数</typeparam>
    /// <typeparam name="TQueryDto">分页查询参数</typeparam>
    public abstract class BaseService<TEntity, TVo, TCreateDto, TUpdateDto, TQueryDto>
        : IBaseService<TVo, TCreateDto, TUpdateDto, TQueryDto>
        where TEntity : BaseEntity
        where TQueryDto : BasePageQueryDto
    {
        /// <summary>
        /// 数据库上下文
        /// </summary>
        protected readonly AppDbContext Context;

        protected BaseService(AppDbContext context)
        {
            Context = context;
        }

        /// <summary>
        /// 只读查询入口（自动排除软删除数据）
        /// </summary>
        protected IQueryable<TEntity> Query => Context.Set<TEntity>().AsNoTracking();

        /// <summary>
        /// 用于异常提示的实体名称，子类可覆盖（默认“资源”）
        /// </summary>
        protected virtual string EntityName => "资源";

        public virtual async Task<PagedResult<TVo>> GetPagedAsync(TQueryDto query, CancellationToken cancellationToken = default)
        {
            var source = ApplyFilters(Query, query);

            var total = await source.CountAsync(cancellationToken);

            var entities = await ApplyOrder(source, query)
                .Skip((query.PageIndex - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToListAsync(cancellationToken);

            var items = entities.Select(ToVo).ToList();

            return new PagedResult<TVo>(items, total, query.PageIndex, query.PageSize);
        }

        public virtual async Task<TVo> GetByIdAsync(int id, CancellationToken cancellationToken = default)
        {
            var entity = await Query.FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
                ?? throw new NotFoundException($"{EntityName}不存在");

            return ToVo(entity);
        }

        public virtual async Task<TVo> CreateAsync(TCreateDto dto, CancellationToken cancellationToken = default)
        {
            await ValidateCreateAsync(dto, cancellationToken);

            var entity = CreateEntity(dto);

            // CreateTime / UpdateTime 由 AppDbContext.SaveChanges 统一赋值
            Context.Set<TEntity>().Add(entity);
            await Context.SaveChangesAsync(cancellationToken);

            return ToVo(entity);
        }

        public virtual async Task<TVo> UpdateAsync(int id, TUpdateDto dto, CancellationToken cancellationToken = default)
        {
            var entity = await GetTrackedEntityAsync(id, cancellationToken);

            await ValidateUpdateAsync(entity, dto, cancellationToken);

            // 客户端回传了版本号：用其作为并发比对的原始值，
            // 与数据库当前版本不一致时 SaveChanges 抛出并发异常（由全局过滤器转 409）
            if (dto is IVersionedUpdateDto versioned && versioned.Version.HasValue)
            {
                Context.Entry(entity).Property(nameof(BaseEntity.Version)).OriginalValue = versioned.Version.Value;
            }

            ApplyUpdate(entity, dto);
            await Context.SaveChangesAsync(cancellationToken);

            return ToVo(entity);
        }

        public virtual async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            var entity = await GetTrackedEntityAsync(id, cancellationToken);

            await ValidateDeleteAsync(new[] { entity }, cancellationToken);

            // 软删除，保留数据
            entity.IsDeleted = true;
            await Context.SaveChangesAsync(cancellationToken);
        }

        /// <summary>
        /// 单次批量操作的最大条数
        /// </summary>
        protected const int MaxBatchSize = 500;

        public virtual async Task<IReadOnlyList<TVo>> CreateManyAsync(IReadOnlyList<TCreateDto> dtos, CancellationToken cancellationToken = default)
        {
            if (dtos.Count == 0 || dtos.Count > MaxBatchSize)
            {
                throw new ParameterValidationException($"批量新增条数必须在 1~{MaxBatchSize} 之间");
            }

            var entities = new List<TEntity>(dtos.Count);
            foreach (var dto in dtos)
            {
                await ValidateCreateAsync(dto, cancellationToken);
                entities.Add(CreateEntity(dto));
            }

            // 单次 SaveChanges：任一条失败（如唯一索引冲突）整批回滚
            Context.Set<TEntity>().AddRange(entities);
            await Context.SaveChangesAsync(cancellationToken);

            return entities.Select(ToVo).ToList();
        }

        public virtual async Task<int> DeleteManyAsync(IReadOnlyList<int> ids, CancellationToken cancellationToken = default)
        {
            if (ids.Count == 0 || ids.Count > MaxBatchSize)
            {
                throw new ParameterValidationException($"批量删除条数必须在 1~{MaxBatchSize} 之间");
            }

            var distinctIds = ids.Distinct().ToList();
            var entities = await Context.Set<TEntity>()
                .Where(e => distinctIds.Contains(e.Id))
                .ToListAsync(cancellationToken);

            await ValidateDeleteAsync(entities, cancellationToken);

            foreach (var entity in entities)
            {
                entity.IsDeleted = true;
            }

            await Context.SaveChangesAsync(cancellationToken);
            return entities.Count;
        }

        public virtual async Task RestoreAsync(int id, CancellationToken cancellationToken = default)
        {
            // 恢复需要绕过软删除全局过滤器
            var entity = await Context.Set<TEntity>().IgnoreQueryFilters()
                .FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
                ?? throw new NotFoundException($"{EntityName}不存在");

            if (!entity.IsDeleted)
            {
                throw new BusinessLogicException($"{EntityName}未被删除，无需恢复");
            }

            entity.IsDeleted = false;
            await Context.SaveChangesAsync(cancellationToken);
        }

        /// <summary>
        /// 附加查询条件（关键字、状态筛选等），默认不过滤
        /// </summary>
        protected virtual IQueryable<TEntity> ApplyFilters(IQueryable<TEntity> source, TQueryDto query) => source;

        /// <summary>
        /// 允许前端排序的字段白名单（实体属性名，忽略大小写），子类可覆盖扩展
        /// </summary>
        protected virtual IReadOnlyList<string> AllowedSortFields { get; } =
            new[] { nameof(BaseEntity.Id), nameof(BaseEntity.CreateTime), nameof(BaseEntity.UpdateTime) };

        /// <summary>
        /// 排序：指定了 SortField 时按白名单动态构建（防任意字段探测/注入），否则按主键倒序
        /// </summary>
        protected virtual IQueryable<TEntity> ApplyOrder(IQueryable<TEntity> source, TQueryDto query)
        {
            if (string.IsNullOrWhiteSpace(query.SortField))
            {
                return source.OrderByDescending(e => e.Id);
            }

            var property = typeof(TEntity).GetProperty(
                query.SortField.Trim(),
                BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);

            if (property is null ||
                !AllowedSortFields.Contains(property.Name, StringComparer.OrdinalIgnoreCase))
            {
                throw new ParameterValidationException($"不支持的排序字段：{query.SortField}，可选：{string.Join(", ", AllowedSortFields)}");
            }

            var parameter = Expression.Parameter(typeof(TEntity), "e");
            var body = Expression.Convert(Expression.Property(parameter, property), typeof(object));
            var selector = Expression.Lambda<Func<TEntity, object>>(body, parameter);

            return string.Equals(query.SortOrder, "asc", StringComparison.OrdinalIgnoreCase)
                ? source.OrderBy(selector)
                : source.OrderByDescending(selector);
        }

        /// <summary>
        /// 新增前校验（如唯一性检查），默认不校验
        /// </summary>
        protected virtual Task ValidateCreateAsync(TCreateDto dto, CancellationToken cancellationToken) => Task.CompletedTask;

        /// <summary>
        /// 更新前校验（如唯一性检查），默认不校验
        /// </summary>
        protected virtual Task ValidateUpdateAsync(TEntity entity, TUpdateDto dto, CancellationToken cancellationToken) => Task.CompletedTask;

        /// <summary>
        /// 删除前校验（单个与批量删除共用，集合级钩子便于做"不能删光某类数据"之类的约束），默认不校验
        /// </summary>
        protected virtual Task ValidateDeleteAsync(IReadOnlyList<TEntity> entities, CancellationToken cancellationToken) => Task.CompletedTask;

        /// <summary>
        /// 实体转视图对象，默认使用 Mapster 按同名字段映射
        /// </summary>
        protected virtual TVo ToVo(TEntity entity) => entity.Adapt<TVo>();

        /// <summary>
        /// 创建参数转实体，默认使用 Mapster 按同名字段映射
        /// </summary>
        protected virtual TEntity CreateEntity(TCreateDto dto) => dto.Adapt<TEntity>()!;

        /// <summary>
        /// 将更新参数映射到已有实体，默认使用 Mapster 覆盖同名字段
        /// </summary>
        protected virtual void ApplyUpdate(TEntity entity, TUpdateDto dto) => dto.Adapt(entity);

        /// <summary>
        /// 按 ID 查询需要跟踪的实体（用于更新/删除），不存在时抛出异常
        /// </summary>
        protected async Task<TEntity> GetTrackedEntityAsync(int id, CancellationToken cancellationToken)
        {
            return await Context.Set<TEntity>().FirstOrDefaultAsync(e => e.Id == id, cancellationToken)
                ?? throw new NotFoundException($"{EntityName}不存在");
        }
    }
}
