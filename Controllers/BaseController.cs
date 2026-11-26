using DemoApi.Models.Common;
using DemoApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace DemoApi.Controllers
{
    /// <summary>
    /// 通用 CRUD 控制器基类：提供标准的分页查询、详情、新增、更新、软删除接口。
    /// 子类只需继承并声明对应的服务、视图对象与 DTO 类型，无需重复编写接口代码。
    /// </summary>
    /// <typeparam name="TServ">业务服务类型</typeparam>
    /// <typeparam name="TVo">返回给前端的视图对象</typeparam>
    /// <typeparam name="TCreateDto">创建参数</typeparam>
    /// <typeparam name="TUpdateDto">更新参数</typeparam>
    /// <typeparam name="TQueryDto">分页查询参数</typeparam>
    [ApiController]
    [Route("api/[controller]")]
    public abstract class BaseController<TServ, TVo, TCreateDto, TUpdateDto, TQueryDto> : ControllerBase
        where TServ : IBaseService<TVo, TCreateDto, TUpdateDto, TQueryDto>
        where TQueryDto : BasePageQueryDto
    {
        /// <summary>
        /// 对应的业务服务
        /// </summary>
        protected readonly TServ Service;

        protected BaseController(TServ service)
        {
            Service = service;
        }

        /// <summary>
        /// 分页查询
        /// </summary>
        /// <param name="query">分页与筛选参数</param>
        [HttpGet]
        public virtual async Task<ApiResponse<PagedResult<TVo>>> GetPaged([FromQuery] TQueryDto query)
        {
            var result = await Service.GetPagedAsync(query);
            return ApiResponse.Ok(result);
        }

        /// <summary>
        /// 根据 ID 查询详情
        /// </summary>
        /// <param name="id">数据唯一标识</param>
        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        public virtual async Task<ApiResponse<TVo>> GetById(int id)
        {
            return ApiResponse.Ok(await Service.GetByIdAsync(id));
        }

        /// <summary>
        /// 新增
        /// </summary>
        /// <param name="dto">创建参数</param>
        [HttpPost]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        public virtual async Task<ApiResponse<TVo>> Create([FromBody] TCreateDto dto)
        {
            return ApiResponse.Ok(await Service.CreateAsync(dto));
        }

        /// <summary>
        /// 更新
        /// </summary>
        /// <param name="id">要更新的数据 ID</param>
        /// <param name="dto">更新参数</param>
        [HttpPut("{id:int}")]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        public virtual async Task<ApiResponse<TVo>> Update(int id, [FromBody] TUpdateDto dto)
        {
            return ApiResponse.Ok(await Service.UpdateAsync(id, dto));
        }

        /// <summary>
        /// 软删除
        /// </summary>
        /// <param name="id">要删除的数据 ID</param>
        [HttpDelete("{id:int}")]
        [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
        public virtual async Task<ApiResponse> Delete(int id)
        {
            await Service.DeleteAsync(id);
            return ApiResponse.Ok(message: "删除成功");
        }
    }
}
