using DemoApi.Models.DTO;
using DemoApi.Models.Entity;
using DemoApi.Models.VO;
using Mapster;

namespace DemoApi.Models.Mapping
{
    /// <summary>
    /// 全局映射配置：实体与 DTO / VO 之间的对应关系在这里统一声明，
    /// 不再为每个实体手写映射扩展方法
    /// </summary>
    public class MappingConfig : IRegister
    {
        public void Register(TypeAdapterConfig config)
        {
            config.NewConfig<UserCreateDto, User>();
            config.NewConfig<UserUpdateDto, User>();
            config.NewConfig<User, UserVO>();
        }
    }
}
