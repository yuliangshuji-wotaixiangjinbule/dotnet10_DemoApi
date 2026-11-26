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
            // Version 由服务端并发机制维护，禁止从更新参数直接映射覆盖
            config.NewConfig<UserUpdateDto, User>().Ignore(dest => dest.Version);
            config.NewConfig<User, UserVO>();
        }
    }
}
