#nullable disable
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MediatR;
using CORE.Models;
using Blogs.APP.Features.Blogs;

//Generated from Custom Microservices Template.
namespace Blogs.API.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class BlogsController : ControllerBase
    {
        private readonly ILogger<BlogsController> _logger;
        private readonly IMediator _mediator;

        // Constructor: injects logger to log the errors to Kestrel Console or Output Window and mediator
        public BlogsController(ILogger<BlogsController> logger, IMediator mediator)
        {
            _logger = logger;
            _mediator = mediator;
        }

        // GET: api/Blogs
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Get()
        {
            try
            {
                // Send a query request to get query response
                var response = await _mediator.Send(new BlogQueryRequest());
                // Convert the query response to a list
                var list = await response.ToListAsync();
                // If there are items, return them with 200 OK
                if (list.Any())
                    return Ok(list);
                // If no items found, return 204 No Content
                return NoContent();
            }
            catch (Exception exception)
            {
                // Log the exception
                _logger.LogError("BlogsGet Exception: " + exception.Message);
                // Return 500 Internal Server Error with an error command response with message
                return StatusCode(StatusCodes.Status500InternalServerError, new CommandResponse(false, "An exception occured during BlogsGet.")); 
            }
        }

        // GET: api/Blogs/5
        [HttpGet("{id}")]
        [AllowAnonymous]
        public async Task<IActionResult> Get(int id)
        {
            try
            {
                // Send a query request to get query response
                var response = await _mediator.Send(new BlogQueryRequest());
                // Find the item with the given id
                var item = await response.SingleOrDefaultAsync(r => r.Id == id);
                // If item found, return it with 200 OK
                if (item is not null)
                    return Ok(item);
                // If item not found, return 204 No Content
                return NoContent();
            }
            catch (Exception exception)
            {
                // Log the exception
                _logger.LogError("BlogsGetById Exception: " + exception.Message);
                // Return 500 Internal Server Error with an error command response with message
                return StatusCode(StatusCodes.Status500InternalServerError, new CommandResponse(false, "An exception occured during BlogsGetById.")); 
            }
        }

		// POST: api/Blogs
        [HttpPost]
        public async Task<IActionResult> Post(BlogAddRequest request)
        {
            try
            {
                // Get the writer of the blog from the authenticated user's token
                request.UserId = Convert.ToInt32(User.Claims.Single(claim => claim.Type == "Id").Value);
                request.UserName = User.Identity.Name;

                // Check if the request model is valid through data annotations
                if (ModelState.IsValid)
                {
                    // Send the create request
                    var response = await _mediator.Send(request);
                    // If creation is successful, return 200 OK with success command response
                    if (response.IsSuccessful)
                    {
                        //return CreatedAtAction(nameof(Get), new { id = response.Id }, response);
                        return Ok(response);
                    }
                    // If creation failed, add error command response message to model state
                    ModelState.AddModelError("BlogsPost", response.Message);
                }
                // Return 400 Bad Request with all data annotation validation error messages and the error command response message if added seperated by |
                return BadRequest(new CommandResponse(false, string.Join("|", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage))));
            }
            catch (Exception exception)
            {
                // Log the exception
                _logger.LogError("BlogsPost Exception: " + exception.Message);
                // Return 500 Internal Server Error with an error command response with message
                return StatusCode(StatusCodes.Status500InternalServerError, new CommandResponse(false, "An exception occured during BlogsPost.")); 
            }
        }

        // PUT: api/Blogs
        [HttpPut]
        public async Task<IActionResult> Put(BlogUpdateRequest request)
        {
            try
            {
                // Check if the user is in Admin role or trying to make the operation on his/her own blog
                var query = await _mediator.Send(new BlogQueryRequest());
                var blog = await query.SingleOrDefaultAsync(b => b.Id == request.Id);
                if (blog is null)
                    return BadRequest(new CommandResponse(false, "Blog not found!"));
                if (!IsOwnBlog(blog.UserId) && !User.IsInRole("Admin"))
                    return BadRequest("You are not authorized for this operation!");

                // Keep the original writer of the blog
                request.UserId = blog.UserId;
                request.UserName = blog.UserName;

                // Check if the request model is valid through data annotations
                if (ModelState.IsValid)
                {
                    // Send the update request
                    var response = await _mediator.Send(request);
                    // If update is successful, return 200 OK with success command response
                    if (response.IsSuccessful)
                    {
                        //return NoContent();
                        return Ok(response);
                    }
                    // If update failed, add error command response message to model state
                    ModelState.AddModelError("BlogsPut", response.Message);
                }
                // Return 400 Bad Request with all data annotation validation error messages and the error command response message if added seperated by |
                return BadRequest(new CommandResponse(false, string.Join("|", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage))));
            }
            catch (Exception exception)
            {
                // Log the exception
                _logger.LogError("BlogsPut Exception: " + exception.Message);
                // Return 500 Internal Server Error with an error command response with message
                return StatusCode(StatusCodes.Status500InternalServerError, new CommandResponse(false, "An exception occured during BlogsPut.")); 
            }
        }

        // DELETE: api/Blogs/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                // Check if the user is in Admin role or trying to make the operation on his/her own blog
                var query = await _mediator.Send(new BlogQueryRequest());
                var blog = await query.SingleOrDefaultAsync(b => b.Id == id);
                if (blog is null)
                    return BadRequest(new CommandResponse(false, "Blog not found!"));
                if (!IsOwnBlog(blog.UserId) && !User.IsInRole("Admin"))
                    return BadRequest("You are not authorized for this operation!");

                // Send the delete request
                var response = await _mediator.Send(new BlogRemoveRequest() { Id = id });
                // If delete is successful, return 200 OK with success command response
                if (response.IsSuccessful)
                {
                    //return NoContent();
                    return Ok(response);
                }
                // If delete failed, add error command response message to model state
                ModelState.AddModelError("BlogsDelete", response.Message);
                // Return 400 Bad Request with the error command response message
                return BadRequest(new CommandResponse(false, string.Join("|", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage))));
            }
            catch (Exception exception)
            {
                // Log the exception
                _logger.LogError("BlogsDelete Exception: " + exception.Message);
                // Return 500 Internal Server Error with an error command response with message
                return StatusCode(StatusCodes.Status500InternalServerError, new CommandResponse(false, "An exception occured during BlogsDelete.")); 
            }
        }

        // For regular users can only make operations on their own blogs
        bool IsOwnBlog(int? userId)
        {
            return userId.ToString() == (User.Claims.SingleOrDefault(
                claim => claim.Type == "Id")?.Value ?? string.Empty);
        }
	}
}
