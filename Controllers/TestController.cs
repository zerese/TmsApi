using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TmsApi.Data;

namespace TmsApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TestController : ControllerBase
{
    private readonly TmsDbContext _context;

    public TestController(TmsDbContext context)
    {
        _context = context;
    }

    // ================================================================
    // EXERCISE 3: PAGINATION
    // ================================================================

    /// <summary>
    /// Get a paged list of students with stable sorting by Name
    /// </summary>
    /// <param name="page">Page number (starts at 1)</param>
    /// <param name="pageSize">Number of items per page (default 20)</param>
    [HttpGet("students/paged")]
    public async Task<IActionResult> GetPagedStudents(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        // Step 1: Always OrderBy first for stable sorting
        var query = _context.Students
            .OrderBy(s => s.Name);  // Stable sort

        // Step 2: Get total count before pagination
        var totalCount = await query.CountAsync();

        // Step 3: Apply pagination (Skip + Take)
        var students = await query
            .Skip((page - 1) * pageSize)  // Skip previous pages
            .Take(pageSize)                // Take only this page's rows
            .ToListAsync();

        // Step 4: Return paged response
        return Ok(new
        {
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize),
            Data = students
        });
    }

    // ================================================================
    // EXERCISE 3: TOP 5 COURSES BY ENROLLMENT
    // ================================================================

    /// <summary>
    /// Get the top 5 courses with the most enrollments
    /// </summary>
    [HttpGet("courses/top-enrolled")]
    public async Task<IActionResult> GetTopEnrolledCourses()
    {
        // SQL generated:
        // SELECT c."Title", (
        //     SELECT COUNT(*) FROM "Enrollments" AS e
        //     WHERE e."CourseId" = c."Id"
        // ) AS "EnrollmentCount"
        // FROM "Courses" AS c
        // ORDER BY "EnrollmentCount" DESC
        // LIMIT 5

        var topCourses = await _context.Courses
            .Select(c => new
            {
                c.Title,
                EnrollmentCount = c.Enrollments.Count  // Subquery in SQL
            })
            .OrderByDescending(x => x.EnrollmentCount)
            .Take(5)
            .ToListAsync();

        return Ok(topCourses);
    }

    // ================================================================
    // EXTRA: Summary Queries
    // ================================================================

    [HttpGet("students/active-count")]
    public async Task<IActionResult> GetActiveStudentsCount()
    {
        var count = await _context.Students
            .Where(s => s.IsActive)
            .CountAsync();

        return Ok(new { ActiveStudents = count });
    }

    [HttpGet("students/average-gpa")]
    public async Task<IActionResult> GetAverageGpa()
    {
        var avgGpa = await _context.Students
            .AverageAsync(s => s.GPA);

        return Ok(new { AverageGPA = avgGpa });
    }
}