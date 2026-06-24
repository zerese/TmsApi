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

    // ===== DEFERRED EXECUTION EXPERIMENT =====
    [HttpGet("deferred")]
    public IActionResult TestDeferred()
    {
        Console.WriteLine("\n>> STEP 1: Building the query object (no database contact)...");
        var query = _context.Students.Where(s => s.GPA >= 3.0m);

        Console.WriteLine("\n>> STEP 2: Appending a sorting clause...");
        var orderedQuery = query.OrderBy(s => s.Name);

        Console.WriteLine(">> STEP 3: Materializing query into a C# List...");
        var results = orderedQuery.ToList();

        Console.WriteLine(">> STEP 4: Materialization finished. List populated.\n");
        return Ok(results);
    }

    // ===== SQL TRANSLATION FAILURE EXPERIMENT =====
    private static bool IsHonorRoll(decimal gpa)
    {
        return gpa >= 3.5m;
    }

    [HttpGet("translation-fail")]
    public IActionResult TestTranslationFail()
    {
        Console.WriteLine("\n>> STEP 1: Running non-translatable query...");
        try
        {
            var students = _context.Students
                .Where(s => IsHonorRoll(s.GPA))
                .ToList();
            return Ok(students);
        }
        catch (Exception ex)
        {
            Console.WriteLine($">>> EXCEPTION CAUGHT: {ex.Message}\n");
            return BadRequest(new { Message = ex.Message });
        }
    }

    // ===== QUERY 1: Active Students with GPA >= 3.0 =====
    [HttpGet("active-honor-students/count")]
    public async Task<int> GetActiveHonorStudentsCount()
    {
        var count = await _context.Students
            .Where(s => s.IsActive && s.GPA >= 3.0m)
            .CountAsync();

        return count;
    }

    // ===== QUERY 2: Courses with Most Enrollments =====
    [HttpGet("course-enrollment-counts")]
    public async Task<List<object>> GetCourseEnrollmentCounts()
    {
        var list = await _context.Courses
            .Select(c => new
            {
                c.Title,
                EnrollmentCount = c.Enrollments.Count
            })
            .OrderByDescending(x => x.EnrollmentCount)
            .ToListAsync();

        return list.Cast<object>().ToList();
    }

    // ===== QUERY 3: Average GPA per Course =====
    [HttpGet("average-gpa-per-course")]
    public async Task<List<object>> GetAverageGpaPerCourse()
    {
        var list = await _context.Enrollments
            .GroupBy(e => e.Course.Title)
            .Select(g => new
            {
                Course = g.Key,
                AverageGPA = g.Average(e => e.Student.GPA)
            })
            .ToListAsync();

        return list.Cast<object>().ToList();
    }

    // ===== QUERY 4A: Students with Zero Enrollments (Subquery) =====
    [HttpGet("students-no-enrollments/subquery")]
    public async Task<List<string>> GetStudentsNoEnrollmentsSubquery()
    {
        var list = await _context.Students
            .Where(s => !s.Enrollments.Any())
            .Select(s => s.Name)
            .ToListAsync();

        return list;
    }

    // ===== QUERY 4B: Students with Zero Enrollments (Left Join) =====
    [HttpGet("students-no-enrollments/leftjoin")]
    public async Task<List<string>> GetStudentsNoEnrollmentsLeftJoin()
    {
        var list = await _context.Students
            .LeftJoin(_context.Enrollments,
                s => s.Id,
                e => e.StudentId,
                (s, e) => new { s, e })
            .Where(x => x.e == null)
            .Select(x => x.s.Name)
            .ToListAsync();

        return list;
    }
}