using DemoApi.Models.Entity;
using Microsoft.EntityFrameworkCore;

namespace DemoApi
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public DbSet<User> User { get; set; }
    }
}
