using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Blogs.APP.Domain;

public class BlogsDbFactory : IDesignTimeDbContextFactory<BlogsDb>
{
    const string CONNECTIONSTRING = "data source=BlogsDB.db";

    public BlogsDb CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<BlogsDb>();
        optionsBuilder.UseSqlite(CONNECTIONSTRING);
        return new BlogsDb(optionsBuilder.Options);
    }

    public void SeedDb()
    {
        var db = CreateDbContext(null);
        
        var BlogTags = db.BlogTags.ToList();
        db.BlogTags.RemoveRange(BlogTags);
        var Blogs = db.Blogs.ToList();
        db.Blogs.RemoveRange(Blogs);
        var Tags = db.Tags.ToList();
        db.Tags.RemoveRange(Tags);
        var userRoles = db.UserRoles.ToList();
        db.UserRoles.RemoveRange(userRoles);
        var roles = db.Roles.ToList();
        db.Roles.RemoveRange(roles);
        var users = db.Users.ToList();
        db.Users.RemoveRange(users);

        db.Database.ExecuteSqlRaw("UPDATE SQLITE_SEQUENCE " + "SET SEQ=0 WHERE NAME='BlogTags'");
        db.Database.ExecuteSqlRaw("UPDATE SQLITE_SEQUENCE " + "SET SEQ=0 WHERE NAME='Blogs'");
        db.Database.ExecuteSqlRaw("UPDATE SQLITE_SEQUENCE " + "SET SEQ=0 WHERE NAME='Tags'");
        db.Database.ExecuteSqlRaw("UPDATE SQLITE_SEQUENCE " + "SET SEQ=0 WHERE NAME='UserRoles'");
        db.Database.ExecuteSqlRaw("UPDATE SQLITE_SEQUENCE " + "SET SEQ=0 WHERE NAME='Roles'");
        db.Database.ExecuteSqlRaw("UPDATE SQLITE_SEQUENCE " + "SET SEQ=0 WHERE NAME='Users'");

        db.Roles.Add(new Role { Name = "Admin" });
        db.Roles.Add(new Role { Name = "User" });
        db.SaveChanges();

        db.Users.Add(new User
        {
            UserName = "admin",
            Password = "admin",
            RegistrationDate = DateTime.Now,
            UserRoles = new List<UserRole>
            {
                new UserRole { RoleId = db.Roles.Single(r => r.Name == "Admin").Id }
            }
        });
        db.Users.Add(new User
        {
            UserName = "user",
            Password = "user",
            RegistrationDate = DateTime.Now,
            UserRoles = new List<UserRole>
            {
                new UserRole { RoleId = db.Roles.Single(r => r.Name == "User").Id }
            }
        });
        db.Tags.Add(new Tag { Name = "Programming" });
        db.SaveChanges();
    }
}