using DemoApi.Models.DTO;
using DemoApi.Models.VO;
using DemoApi.Services;

namespace DemoApi.Controllers
{
    /// <summary>
    /// 用户管理 API 控制器：标准 CRUD 接口由 BaseController 提供，
    /// 后续新增业务实体时按同样方式继承即可
    /// </summary>
    public class UsersController : BaseController<IUserService, UserVO, UserCreateDto, UserUpdateDto, UserQueryDto>
    {
        public UsersController(IUserService service) : base(service)
        {
        }
    }
}
