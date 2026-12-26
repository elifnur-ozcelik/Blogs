using CORE.Domain;
using CORE.Models;
using CORE.Services;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Blogs.APP.Domain;


namespace Blogs.APP.Features.Blogs
{
    public class BlogAddRequest : Record, IRequest<CommandResponse>
    {
        
        [Required(ErrorMessage = "{0} is required!")]
        [StringLength(150,
            ErrorMessage = "{0} must be maximum {1} characters!")]
        public string Title { get; set; }

        [Required(ErrorMessage = "{0} is required!")]
        [StringLength(2500,
            ErrorMessage = "{0} must be maximum {1} characters!")]
        public string Content { get; set; }

        // Assigned from the token in the controller
        [JsonIgnore]
        public string UserName { get; set; }

        [Required(ErrorMessage = "{0} is required!")]
        [Range(0, 5, ErrorMessage = "{0} must be between {1} and {2}!")]
        public decimal? Rating { get; set; }

        // Assigned from the token in the controller
        [JsonIgnore]
        public int? UserId { get; set; }


        // Optional, a blog can be created without any tags
        public List<int> TagIds { get; set; } = new();
    }

    public class BlogAddHandler : DbService<Blog>,
        IRequestHandler<BlogAddRequest, CommandResponse>
    {

        public BlogAddHandler(DbContext db) : base(db)
        {
        }

        public async Task<CommandResponse> Handle(
            BlogAddRequest request, CancellationToken cancellationToken)
        {
            if (await DbQuery().AnyAsync(b =>
                b.UserId == request.UserId &&
                b.Title == request.Title.Trim(), cancellationToken
                ))
                return Error("User already has a blog with the same title!");

            var blogEntity = new Blog
            {
                Title = request.Title.Trim(),
                Content = request.Content.Trim(),
                UserName = request.UserName.Trim(),
                PublishDate = DateTime.Now,
                Rating = request.Rating ?? 0,
                UserId = request.UserId ?? 0,
                TagIds = request.TagIds ?? new()
            };

            await DbAddAsync(blogEntity, cancellationToken);

            return Success(blogEntity.Id, "Blog created successfully.");
        }
    }
}
