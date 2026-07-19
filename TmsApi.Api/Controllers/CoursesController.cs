using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TmsApi.Application.DTOs;
using TmsApi.Application.Interfaces;
using TmsApi.Domain.Entities;
using TmsApi.Infrastructure.Persistence;
namespace TmsApi.Api.Controllers;

[ApiController]
[Route("api/courses")]
[Tags("Courses")]
[Produces("application/json")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public class CoursesController : ControllerBase
{
    private readonly ICourseService _courseService;
    private readonly TmsDbContext _context;
    private readonly LinkGenerator _linkGenerator;

    public CoursesController(ICourseService courseService, TmsDbContext context, LinkGenerator linkGenerator)
    {
        _courseService = courseService;
        _context = context;
        _linkGenerator = linkGenerator;
    }

    // ================================================================
    // GET /api/courses - Paginated list
    // ================================================================
    [HttpGet]
    [ProducesResponseType(typeof(PageResponse<CourseResponse>), StatusCodes.Status200OK)]
    [EndpointSummary("List courses with pagination")]
    [EndpointDescription("Returns a paginated, optionally filtered list of TMS courses. PageSize is capped at 50.")]
    public async Task<IActionResult> GetCourses([FromQuery] PageRequest request, CancellationToken ct)
    {
        var result = await _courseService.GetCoursesAsync(request, ct);
        return Ok(result);
    }

    // ================================================================
    // GET /api/courses/{id} - Get one course with HATEOAS links
    // ================================================================
    [HttpGet("{id}", Name = nameof(GetCourseById))]
    [ProducesResponseType(typeof(CourseDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [EndpointSummary("Get a course by ID")]
    [EndpointDescription("Returns course details with HATEOAS links. Returns 404 if the course does not exist.")]
    public async Task<IActionResult> GetCourseById(int id, CancellationToken ct)
    {
        try
        {
            var course = await _courseService.GetCourseDetailAsync(id, ct);
            var isFull = await _courseService.IsCourseFullAsync(id, ct);

            // Generate HATEOAS links
            var links = new List<LinkDto>();

            // Self link
            var selfUrl = _linkGenerator.GetPathByName(
                HttpContext,
                nameof(GetCourseById),
                new { id });
            links.Add(new LinkDto(selfUrl!, "self", "GET"));

            // Update link
            links.Add(new LinkDto($"/api/courses/{id}", "update", "PUT"));

            // Delete link
            links.Add(new LinkDto($"/api/courses/{id}", "delete", "DELETE"));

            // Enrollments list link
            var enrollmentsUrl = _linkGenerator.GetPathByName(
                HttpContext,
                "ListCourseEnrollments",
                new { courseId = id });
            links.Add(new LinkDto(enrollmentsUrl!, "enrollments", "GET"));

            // Enroll link (only if course is not full)
            if (!isFull)
            {
                links.Add(new LinkDto($"/api/courses/{id}/enrollments", "enroll", "POST"));
            }

            course.Links = links;

            return Ok(course);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Course not found",
                Status = StatusCodes.Status404NotFound,
                Detail = $"Course with ID {id} does not exist."
            });
        }
    }

    // ================================================================
    // POST /api/courses - Create a course
    // ================================================================
    [HttpPost]
    [ProducesResponseType(typeof(CourseResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [EndpointSummary("Create a new course")]
    [EndpointDescription("Creates a course with a unique code. Returns 409 if the course code already exists.")]
    public async Task<IActionResult> CreateCourse(CreateCourseRequest request, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(request.Code))
        {
            var errors = new ValidationProblemDetails();
            errors.Errors.Add("Code", new[] { "Course code is required" });
            return BadRequest(errors);
        }

        if (string.IsNullOrEmpty(request.Title))
        {
            var errors = new ValidationProblemDetails();
            errors.Errors.Add("Title", new[] { "Course title is required" });
            return BadRequest(errors);
        }

        if (request.Capacity <= 0)
        {
            var errors = new ValidationProblemDetails();
            errors.Errors.Add("Capacity", new[] { "Capacity must be greater than 0" });
            return BadRequest(errors);
        }

        var exists = await _courseService.CourseCodeExistsAsync(request.Code, ct);
        if (exists)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Course code already exists",
                Status = StatusCodes.Status409Conflict,
                Detail = $"Course code '{request.Code}' already exists."
            });
        }

        var course = await _courseService.CreateCourseAsync(request, ct);

        return CreatedAtAction(
            nameof(GetCourseById),
            new { id = course.Id },
            course
        );
    }

    // ================================================================
    // PUT /api/courses/{id} - Update a course
    // ================================================================
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(CourseResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [EndpointSummary("Update a course")]
    [EndpointDescription("Updates an existing course. Returns 409 if the course code already exists on another course.")]
    public async Task<IActionResult> UpdateCourse(int id, UpdateCourseRequest request, CancellationToken ct)
    {
        try
        {
            var course = await _context.Courses.FindAsync(new object[] { id }, ct);

            if (course == null)
            {
                return NotFound(new ProblemDetails
                {
                    Title = "Course not found",
                    Status = StatusCodes.Status404NotFound,
                    Detail = $"Course with ID {id} does not exist."
                });
            }

            if (string.IsNullOrEmpty(request.Title))
            {
                var errors = new ValidationProblemDetails();
                errors.Errors.Add("Title", new[] { "Course title is required" });
                return BadRequest(errors);
            }

            if (request.Capacity <= 0)
            {
                var errors = new ValidationProblemDetails();
                errors.Errors.Add("Capacity", new[] { "Capacity must be greater than 0" });
                return BadRequest(errors);
            }

            var exists = await _context.Courses
                .AnyAsync(c => c.Code == request.Code && c.Id != id);

            if (exists)
            {
                return Conflict(new ProblemDetails
                {
                    Title = "Course code already exists",
                    Status = StatusCodes.Status409Conflict,
                    Detail = $"Course code '{request.Code}' already exists on another course."
                });
            }

            course.Code = request.Code;
            course.Title = request.Title;
            course.Capacity = request.Capacity;

            await _context.SaveChangesAsync(ct);

            var response = new CourseResponse
            {
                Id = course.Id,
                Code = course.Code,
                Title = course.Title,
                Capacity = course.Capacity,
                EnrolledCount = await _context.Enrollments.CountAsync(e => e.CourseId == id)
            };

            return Ok(response);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Course not found",
                Status = StatusCodes.Status404NotFound,
                Detail = $"Course with ID {id} does not exist."
            });
        }
    }

    // ================================================================
    // DELETE /api/courses/{id} - Delete a course
    // ================================================================
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [EndpointSummary("Delete a course")]
    [EndpointDescription("Deletes a course. Returns 409 if the course has existing enrollments.")]
    public async Task<IActionResult> DeleteCourse(int id, CancellationToken ct)
    {
        try
        {
            var course = await _context.Courses.FindAsync(new object[] { id }, ct);

            if (course == null)
            {
                return NotFound(new ProblemDetails
                {
                    Title = "Course not found",
                    Status = StatusCodes.Status404NotFound,
                    Detail = $"Course with ID {id} does not exist."
                });
            }

            var hasEnrollments = await _context.Enrollments
                .AnyAsync(e => e.CourseId == id);

            if (hasEnrollments)
            {
                return Conflict(new ProblemDetails
                {
                    Title = "Cannot delete course",
                    Status = StatusCodes.Status409Conflict,
                    Detail = "Cannot delete course with existing enrollments."
                });
            }

            _context.Courses.Remove(course);
            await _context.SaveChangesAsync(ct);

            return NoContent();
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Course not found",
                Status = StatusCodes.Status404NotFound,
                Detail = $"Course with ID {id} does not exist."
            });
        }
    }
}