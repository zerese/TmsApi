using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TmsApi.Application.DTOs;
using TmsApi.Application.Interfaces;
using TmsApi.Domain.Entities;
using TmsApi.Infrastructure.Persistence;
namespace TmsApi.Api.Controllers;

[ApiController]
[Route("api/courses/{courseId:int}/enrollments")]
[Tags("Enrollments")]
[Produces("application/json")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public class EnrollmentsController : ControllerBase
{
    private readonly TmsDbContext _context;
    private readonly ICourseService _courseService;

    public EnrollmentsController(TmsDbContext context, ICourseService courseService)
    {
        _context = context;
        _courseService = courseService;
    }

    // ================================================================
    // GET /api/courses/{courseId}/enrollments - List enrollments for a course
    // ================================================================
    [HttpGet(Name = "ListCourseEnrollments")]
    [ProducesResponseType(typeof(IReadOnlyList<EnrollmentResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [EndpointSummary("List enrollments for a course")]
    [EndpointDescription("Returns all enrollments for a specific course.")]
    public async Task<IActionResult> GetEnrollments(int courseId, CancellationToken ct)
    {
        var courseExists = await _context.Courses.AnyAsync(c => c.Id == courseId, ct);
        if (!courseExists)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Course not found",
                Status = StatusCodes.Status404NotFound,
                Detail = $"Course with ID {courseId} does not exist."
            });
        }

        var enrollments = await _context.Enrollments
            .AsNoTracking()
            .Where(e => e.CourseId == courseId)
            .Include(e => e.Student)
            .Select(e => new EnrollmentResponseDto
            {
                Id = e.Id,
                StudentId = e.StudentId,
                StudentName = e.Student.Name,
                CourseId = e.CourseId,
                Grade = e.Grade,
                EnrolledAt = e.EnrolledAt
            })
            .ToListAsync(ct);

        return Ok(enrollments);
    }

    // ================================================================
    // GET /api/courses/{courseId}/enrollments/{id} - Get one enrollment
    // ================================================================
    [HttpGet("{id:int}", Name = nameof(GetEnrollment))]
    [ProducesResponseType(typeof(EnrollmentResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [EndpointSummary("Get one enrollment for a course")]
    [EndpointDescription("Returns a specific enrollment by ID.")]
    public async Task<IActionResult> GetEnrollment(int courseId, int id, CancellationToken ct)
    {
        var enrollment = await _context.Enrollments
            .AsNoTracking()
            .Where(e => e.CourseId == courseId && e.Id == id)
            .Include(e => e.Student)
            .Select(e => new EnrollmentResponseDto
            {
                Id = e.Id,
                StudentId = e.StudentId,
                StudentName = e.Student.Name,
                CourseId = e.CourseId,
                Grade = e.Grade,
                EnrolledAt = e.EnrolledAt
            })
            .FirstOrDefaultAsync(ct);

        if (enrollment == null)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Enrollment not found",
                Status = StatusCodes.Status404NotFound,
                Detail = $"Enrollment with ID {id} for course {courseId} does not exist."
            });
        }

        return Ok(enrollment);
    }

    // ================================================================
    // POST /api/courses/{courseId}/enrollments - Enroll a student
    // ================================================================
    [HttpPost]
    [ProducesResponseType(typeof(EnrollmentResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [EndpointSummary("Enroll a student in a course")]
    [EndpointDescription("Returns 404 if the course does not exist, 409 if the course has reached capacity.")]
    public async Task<IActionResult> EnrollStudent(int courseId, EnrollStudentRequest request, CancellationToken ct)
    {
        if (request.StudentId <= 0)
        {
            var errors = new ValidationProblemDetails();
            errors.Errors.Add("StudentId", new[] { "Valid StudentId is required" });
            return BadRequest(errors);
        }

        try
        {
            var enrollment = await _courseService.EnrollStudentAsync(request.StudentId, courseId, ct);

            var response = new EnrollmentResponseDto
            {
                Id = enrollment.Id,
                StudentId = enrollment.StudentId,
                CourseId = enrollment.CourseId,
                Grade = enrollment.Grade,
                EnrolledAt = enrollment.EnrolledAt
            };

            // Get student name
            var student = await _context.Students.FindAsync(new object[] { request.StudentId }, ct);
            if (student != null)
            {
                response.StudentName = student.Name;
            }

            return CreatedAtAction(
                nameof(GetEnrollment),
                new { courseId = courseId, id = enrollment.Id },
                response
            );
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Resource not found",
                Status = StatusCodes.Status404NotFound,
                Detail = ex.Message
            });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new ProblemDetails
            {
                Title = "Enrollment failed",
                Status = StatusCodes.Status409Conflict,
                Detail = ex.Message
            });
        }
    }
}

// ================================================================
// DTOs for Enrollment
// ================================================================
public class EnrollmentResponseDto
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public int CourseId { get; set; }
    public decimal? Grade { get; set; }
    public DateTime EnrolledAt { get; set; }
}

public class EnrollStudentRequest
{
    public int StudentId { get; set; }
}