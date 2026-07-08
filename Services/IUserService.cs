using DemoApi.Models.Entity;

namespace DemoApi.Services
{
    /// <summary>
    /// 用户服务接口，定义用户相关的业务操作
    /// </summary>
    public interface IUserService
    {
        /// <summary>
        /// 获取所有未删除的用户列表
        /// </summary>
        /// <returns>包含所有活跃用户的枚举集合</returns>
        Task<IEnumerable<User>> GetAllAsync();

        /// <summary>
        /// 根据用户ID获取指定用户信息
        /// </summary>
        /// <param name="id">用户唯一标识ID</param>
        /// <returns>如果找到则返回用户对象，否则返回 null</returns>
        Task<User?> GetByIdAsync(int id);

        /// <summary>
        /// 创建新用户
        /// </summary>
        /// <param name="user">要创建的用户实体对象</param>
        /// <returns>创建成功后的用户对象（包含自增ID和默认时间戳）</returns>
        Task<User> CreateAsync(User user);

        /// <summary>
        /// 更新现有用户信息
        /// </summary>
        /// <param name="user">包含更新数据的用户对象（必须包含有效的 Id）</param>
        /// <returns>更新成功返回 true，如果用户不存在或已被删除则返回 false</returns>
        Task<bool> UpdateAsync(User user);

        /// <summary>
        /// 软删除指定用户（将 IsDeleted 标记为 true）
        /// </summary>
        /// <param name="id">要删除的用户ID</param>
        /// <returns>删除成功返回 true，如果用户不存在或已被删除则返回 false</returns>
        Task<bool> DeleteAsync(int id);
    }
}