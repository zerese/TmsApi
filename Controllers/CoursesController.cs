using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TmsApi.Data;
using TmsApi.DTOs;
using TmsApi.Entities;
using TmsApi.Interfaces;

namespace TmsApi.Controllers;

[ApiController]
[Route("api/courses")]
public class CoursesController : ControllerBase
{
    private readonly ICourseService _courseService;
    private readonly TmsDbContext _context;

    public CoursesController(ICourseService courseService, TmsDbContext context)
    {
        _courseService = courseService;
        _context = context;
    }

    // ================================================================
    // GET /api/courses - Paginated list
    // ================================================================
    [HttpGet]
    public async Task<IActionResult> GetCourses([FromQuery] PageRequest request, CancellationToken ct)
    {
        var result = await _courseService.GetCoursesAsync(request, ct);
        return Ok(result);
    }

    // ================================================================
    // GET /api/courses/{id} - Get one course
    // ================================================================
    [HttpGet("{id}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
    {
        try
        {
            var course = await _courseService.GetCourseByIdAsync(id, ct);
            return Ok(course);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { Error = $"Course with ID {id} not found" });
        }
    }

    // ================================================================
    // POST /api/courses - Create a course
    // ================================================================
    [HttpPost]
    public async Task<IActionResult> Create(CreateCourseRequest request, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(request.Code))
            return BadRequest(new { Error = "Course code is required" });

        if (string.IsNullOrEmpty(request.Title))
            return BadRequest(new { Error = "Course title is required" });

        if (request.Capacity <= 0)
            return BadRequest(new { Error = "Capacity must be greater than 0" });

        var exists = await _courseService.CourseCodeExistsAsync(request.Code, ct);
        if (exists)
            return Conflict(new { Error = $"Course code '{request.Code}' already exists" });

        var course = await _courseService.CreateCourseAsync(request, ct);

        return CreatedAtAction(nameof(Get), new { id = course.Id }, course);
    }

    // ================================================================
    // PUT /api/courses/{id} - Update a course
    // ================================================================
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, UpdateCourseRequest request, CancellationToken ct)
    {
        try
        {
            var course = await _context.Courses.FindAsync(new object[] { id }, ct);
            
            if (course == null)
                return NotFound(new { Error = $"Course with ID {id} not found" });

            if (string.IsNullOrEmpty(request.Title))
                return BadRequest(new { Error = "Course title is required" });

            if (request.Capacity <= 0)
                return BadRequest(new { Error = "Capacity must be greater than 0" });

            // Check if code exists (excluding current course)
            var exists = await _context.Courses
                .AnyAsync(c => c.Code == request.Code && c.Id != id);

            if (exists)
                return Conflict(new { Error = $"Course code '{request.Code}' already exists" });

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
                EnrolledCount = await _context.Enrollments
                    .CountAsync(e => e.CourseId == id)
            };

            return Ok(response);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { Error = $"Course with ID {id} not found" });
        }
    }

    // ================================================================
    // DELETE /api/courses/{id} - Delete a course
    // ================================================================
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        try
        {
            var course = await _context.Courses.FindAsync(new object[] { id }, ct);
            
            if (course == null)
                return NotFound(new { Error = $"Course with ID {id} not found" });

            var hasEnrollments = await _context.Enrollments
                .AnyAsync(e => e.CourseId == id);

            if (hasEnrollments)
                return Conflict(new { Error = "Cannot delete course with existing enrollments" });

            _context.Courses.Remove(course);
            await _context.SaveChangesAsync(ct);

            return NoContent();
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { Error = $"Course with ID {id} not found" });
        }
    }

    // ================================================================
    // POST /api/courses/{courseId}/enrollments - Enroll a student
    // ================================================================
    [HttpPost("{courseId}/enrollments")]
    public async Task<IActionResult> EnrollStudent(int courseId, [FromBody] EnrollStudentRequest request, CancellationToken ct)
    {
        try
        {
            var enrollment = await _courseService.EnrollStudentAsync(request.StudentId, courseId, ct);
            
            return CreatedAtAction(nameof(Get), new { id = courseId }, new
            {
                enrollment.Id,
                enrollment.StudentId,
                enrollment.CourseId,
                enrollment.Grade,
                enrollment.EnrolledAt
            });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { Error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { Error = ex.Message });
        }
    }
}

// ================================================================
// DTO for enrollment request
// ================================================================
public class EnrollStudentRequest
{
    public int StudentId { get; set; }
}