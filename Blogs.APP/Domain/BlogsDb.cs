
using Microsoft.EntityFrameworkCore;

namespace Blogs.APP.Domain
{
    public class BlogsDb : DbContext
    {
        public DbSet<Blog> Blogs { get; set; }
        public DbSet<Tag> Tags { get; set; }
        public DbSet<BlogTag> BlogTags { get; set; }

        public DbSet<User> Users { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<UserRole> UserRoles { get; set; }
        public DbSet<Status> Statuses { get; set; }

        public BlogsDb(DbContextOptions options) : base(options)
        {
        }
    }
}
