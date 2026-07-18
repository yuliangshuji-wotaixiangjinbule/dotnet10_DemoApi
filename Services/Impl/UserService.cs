using DemoApi.Models.Entity;
using Microsoft.EntityFrameworkCore;
namespace DemoApi.Services.Impl
{
    public class UserService : IUserService
    {
        private readonly AppDbContext _context;

        public UserService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<User>> GetAllAsync()
        {
            try
            {
                // 只查询未删除的用户
                return await _context.User
                    .Where(u => !u.IsDeleted)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                return Enumerable.Empty<User>();
            }

        }

        public async Task<User?> GetByIdAsync(int id)
        {
            return await _context.User
                .FirstOrDefaultAsync(u => u.Id == id && !u.IsDeleted);
        }

        public async Task<User> CreateAsync(User user)
        {
            try
            {
                user.CreateTime = DateTime.UtcNow;
                user.UpdateTime = DateTime.UtcNow;
                user.IsDeleted = false;

                _context.User.Add(user);
                await _context.SaveChangesAsync();
                return user;
            }
            catch (Exception e)
            {
                throw new Exception(e.Message);
            }

        }

        public async Task<bool> UpdateAsync(User user)
        {
            var existingUser = await _context.User
                .FirstOrDefaultAsync(u => u.Id == user.Id && !u.IsDeleted);
            if (existingUser == null) return false;

            // 只更新允许修改的字段
            existingUser.Name = user.Name;
            existingUser.Age = user.Age;
            existingUser.Email = user.Email;
            existingUser.Gender = user.Gender;
            existingUser.UpdateTime = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var user = await _context.User
                .FirstOrDefaultAsync(u => u.Id == id && !u.IsDeleted);
            if (user == null) return false;

            // 软删除，保留数据
            user.IsDeleted = true;
            user.UpdateTime = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return true;
        }
    }

}

