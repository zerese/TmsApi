using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TmsApi.Application.DTOs;
using TmsApi.Application.Interfaces;
using TmsApi.Domain.Entities;
using TmsApi.Infrastructure.Persistence;
namespace TmsApi.Api.Controllers;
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
    // EXERCISE 7: N+1 DEMONSTRATION
    // ================================================================

    /// <summary>
    /// Part A: Intentional N+1 - BAD practice
    /// Produces 1 + N SQL queries
    /// </summary>
    [HttpGet("students/n-plus-one/bad")]
    public async Task<IActionResult> GetStudentsWithCountBad()
    {
        Console.WriteLine("\n=== EXERCISE 7A: N+1 (BAD) ===");
        Console.WriteLine("This will produce 1 + N SQL queries!");
        
        // Query 1: Load all students
        var students = await _context.Students
            .AsNoTracking()
            .ToListAsync();

        var results = new List<object>();

        // Query N: For each student, count enrollments
        foreach (var s in students)
        {
            var count = await _context.Enrollments
                .AsNoTracking()
                .CountAsync(e => e.StudentId == s.Id);
                
            results.Add(new { s.Name, EnrollmentCount = count });
        }

        Console.WriteLine($"Loaded {students.Count} students with {students.Count + 1} SQL queries!");
        return Ok(results);
    }

    /// <summary>
    /// Part B: Fixed - Single query with projection
    /// Produces only 1 SQL query with subquery
    /// </summary>
    [HttpGet("students/n-plus-one/fixed")]
    public async Task<IActionResult> GetStudentsWithCountFixed()
    {
        Console.WriteLine("\n=== EXERCISE 7B: N+1 FIXED (GOOD) ===");
        Console.WriteLine("This will produce only 1 SQL query!");
        
        // Single query - EF translates s.Enrollments.Count to SQL subquery
        var report = await _context.Students
            .AsNoTracking()
            .Select(s => new
            {
                s.Name,
                EnrollmentCount = s.Enrollments.Count  // Becomes SQL subquery
            })
            .ToListAsync();

        Console.WriteLine($"Loaded {report.Count} students with 1 SQL query!");
        return Ok(report);
    }

    /// <summary>
    /// Alternative: Using Include (loads full enrollment objects)
    /// </summary>
    [HttpGet("students/n-plus-one/include")]
    public async Task<IActionResult> GetStudentsWithInclude()
    {
        Console.WriteLine("\n=== EXERCISE 7B: Using Include ===");
        
        // Single query with Include - loads all data in one go
        var students = await _context.Students
            .AsNoTracking()
            .Include(s => s.Enrollments)
            .ToListAsync();

        var results = students.Select(s => new
        {
            s.Name,
            EnrollmentCount = s.Enrollments.Count
        });

        Console.WriteLine($"Loaded {students.Count} students with their enrollments in 1 SQL query!");
        return Ok(results);
    }

    // ================================================================
    // EXERCISE 9: Bulk Archive
    // ================================================================

    /// <summary>
    /// Bulk archive old enrollments using ExecuteUpdateAsync
    /// Produces a single UPDATE statement
    /// </summary>
    [HttpPost("enrollments/archive-bulk")]
    public async Task<IActionResult> ArchiveOldEnrollments([FromQuery] int yearCutoff = 2021)
    {
        Console.WriteLine("\n=== EXERCISE 9: Bulk Archive ===");
        Console.WriteLine($"Archiving enrollments from year < {yearCutoff}");
        
        // One SQL UPDATE statement - no data loaded into memory
        var rowsUpdated = await _context.Enrollments
            .Where(e => e.Year < yearCutoff && !e.IsArchived)
            .ExecuteUpdateAsync(s => s
                .SetProperty(e => e.IsArchived, true));

        Console.WriteLine($"Archived {rowsUpdated} enrollments with 1 SQL UPDATE!");
        return Ok(new { ArchivedCount = rowsUpdated });
    }

    // ================================================================
    // EXERCISE 9: Soft Delete Demo
    // ================================================================

    /// <summary>
    /// Soft delete a student (sets IsDeleted = true)
    /// </summary>
    [HttpPost("students/{id}/soft-delete")]
    public async Task<IActionResult> SoftDeleteStudent(int id)
    {
        var student = await _context.Students.FindAsync(id);
        if (student == null)
            return NotFound();

        student.IsDeleted = true;
        await _context.SaveChangesAsync();

        return Ok(new { Message = $"Student {student.Name} soft deleted" });
    }

    /// <summary>
    /// Restore a soft-deleted student (sets IsDeleted = false)
    /// Uses IgnoreQueryFilters() to find deleted students
    /// </summary>
    [HttpPost("students/{id}/restore")]
    public async Task<IActionResult> RestoreStudent(int id)
    {
        // IgnoreQueryFilters() allows us to find soft-deleted students
        var student = await _context.Students
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(s => s.Id == id);

        if (student == null)
            return NotFound();

        student.IsDeleted = false;
        await _context.SaveChangesAsync();

        return Ok(new { Message = $"Student {student.Name} restored" });
    }

    /// <summary>
    /// Get all students (normal query - excludes soft-deleted)
    /// </summary>
    [HttpGet("students/all")]
    public async Task<IActionResult> GetAllStudents()
    {
        var students = await _context.Students
            .Select(s => new
            {
                s.Id,
                s.Name,
                s.IsDeleted,
                s.IsActive
            })
            .ToListAsync();

        return Ok(students);
    }

    /// <summary>
    /// Admin view - includes soft-deleted students
    /// </summary>
    [HttpGet("students/admin/all")]
    public async Task<IActionResult> GetAllStudentsAdmin()
    {
        // IgnoreQueryFilters() bypasses the soft-delete filter
        var students = await _context.Students
            .IgnoreQueryFilters()
            .Select(s => new
            {
                s.Id,
                s.Name,
                s.IsDeleted,
                s.IsActive
            })
            .ToListAsync();

        return Ok(students);
    }

    // ================================================================
    // EXERCISE 8: Concurrency Test
    // ================================================================

    /// <summary>
    /// Simulate a concurrency conflict
    /// </summary>
    [HttpPost("students/concurrency-test")]
    public async Task<IActionResult> ConcurrencyTest()
    {
        Console.WriteLine("\n=== EXERCISE 8: Concurrency Test ===");
        Console.WriteLine("Simulating two users editing the same record...");
        
        try
        {
            // Simulate two concurrent saves
            // In real scenario, this would be two separate requests
            // For demo, we'll simulate with a single request
            
            // Get a student
            var student = await _context.Students.FirstOrDefaultAsync();
            if (student == null)
                return BadRequest("No students found");

            // Simulate User A loading the student
            var studentA = await _context.Students.FindAsync(student.Id);
            // Simulate User B loading the same student
            var studentB = await _context.Students.FindAsync(student.Id);

            // User A updates name and saves
            studentA.Name = "Updated by User A";
            _context.Entry(studentA).State = EntityState.Modified;
            await _context.SaveChangesAsync();

            // User B updates GPA and tries to save - should throw concurrency exception
            studentB.GPA = 4.0m;
            _context.Entry(studentB).State = EntityState.Modified;
            await _context.SaveChangesAsync();

            return Ok(new { Message = "No concurrency conflict (should not happen with proper versioning)" });
        }
        catch (DbUpdateConcurrencyException ex)
        {
            Console.WriteLine($"✅ Concurrency exception caught: {ex.Message}");
            return Conflict(new 
            { 
                Message = "Concurrency conflict detected! The record was modified by another user.",
                Error = ex.Message
            });
        }
    }
}