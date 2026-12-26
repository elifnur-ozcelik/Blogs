using CORE.Domain;
using CORE.Models;
using CORE.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using Blogs.APP.Domain;

namespace Blogs.APP.Features.Users
{
    public class UserAddRequest : Record, IRequest<CommandResponse>
    {
        [Required(ErrorMessage = "{0} is required!")]
        [StringLength(30, MinimumLength = 3,
            ErrorMessage = "{0} must be minimum {2} maximum {1} characters!")]
        public string UserName { get; set; }

        [Required(ErrorMessage = "{0} is required!")]
        [StringLength(15, MinimumLength = 3,
            ErrorMessage = "{0} must be minimum {2} maximum {1} characters!")]
        public string Password { get; set; }

        [StringLength(50, ErrorMessage = "{0} must be maximum {1} characters!")]
        public string FirstName { get; set; }

        [StringLength(50, ErrorMessage = "{0} must be maximum {1} characters!")]
        public string LastName { get; set; }

        [Required(ErrorMessage = "At least one role is required!")]
        public List<int> RoleIds { get; set; }
    }

    public class UserAddHandler : DbService<User>,
        IRequestHandler<UserAddRequest, CommandResponse>
    {
        public UserAddHandler(DbContext db) : base(db)
        {
        }

        public async Task<CommandResponse> Handle(
            UserAddRequest request, CancellationToken cancellationToken)
        {
            if (await DbQuery().AnyAsync(u =>
                u.UserName == request.UserName.Trim(), cancellationToken
                ))
                return Error("User with the same user name exists!");

            var userEntity = new User
            {
                UserName = request.UserName.Trim(),
                Password = request.Password.Trim(),
                FirstName = request.FirstName?.Trim(),
                LastName = request.LastName?.Trim(),
                RegistrationDate = DateTime.Now,
                RoleIds = request.RoleIds
            };

            await DbAddAsync(userEntity, cancellationToken);

            return Success(userEntity.Id, "User created successfully.");
        }
    }
}
