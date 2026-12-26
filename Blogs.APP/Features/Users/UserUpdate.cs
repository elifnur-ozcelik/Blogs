using CORE.Domain;
using CORE.Models;
using CORE.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using Blogs.APP.Domain;

namespace Blogs.APP.Features.Users
{
    public class UserUpdateRequest : Record, IRequest<CommandResponse>
    {
        [Required, StringLength(30, MinimumLength = 3)]
        public string UserName { get; set; }

        [Required, StringLength(15, MinimumLength = 3)]
        public string Password { get; set; }

        [StringLength(50)]
        public string FirstName { get; set; }

        [StringLength(50)]
        public string LastName { get; set; }

        [Required]
        public List<int> RoleIds { get; set; }
    }

    public class UserUpdateHandler : DbService<User>,
        IRequestHandler<UserUpdateRequest, CommandResponse>
    {
        public UserUpdateHandler(DbContext db) : base(db)
        {
        }

        protected override IQueryable<User> DbQuery()
        {
            return base.DbQuery().Include(u => u.UserRoles);
        }

        public async Task<CommandResponse> Handle(UserUpdateRequest request,
            CancellationToken cancellationToken)
        {
            if (await DbQuery().AnyAsync(u => u.Id != request.Id &&
                u.UserName == request.UserName.Trim(), cancellationToken))
                return Error("User with the same user name exists!");

            var userEntity = await DbSingleAsync(request.Id, cancellationToken);
            if (userEntity is null)
                return Error("User not found!");

            if (request.RoleIds is not null)
                DbRemove(userEntity.UserRoles);

            userEntity.UserName = request.UserName.Trim();
            userEntity.Password = request.Password.Trim();
            userEntity.FirstName = request.FirstName?.Trim();
            userEntity.LastName = request.LastName?.Trim();
            userEntity.RoleIds = request.RoleIds;

            await DbUpdateAsync(userEntity, cancellationToken);

            return Success(userEntity.Id, "User updated successfully!");
        }
    }
}
