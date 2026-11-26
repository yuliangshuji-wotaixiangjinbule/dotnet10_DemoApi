using DemoApi.Models.DTO;
using DemoApi.Models.VO;

namespace DemoApi.Services
{
    /// <summary>
    /// 用户服务接口，标准 CRUD 能力来自 IBaseService
    /// </summary>
    public interface IUserService : IBaseService<UserVO, UserCreateDto, UserUpdateDto, UserQueryDto>
    {
    }
}
