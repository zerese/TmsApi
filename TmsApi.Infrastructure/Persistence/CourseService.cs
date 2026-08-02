using Microsoft.EntityFrameworkCore;
using TmsApi.Application.DTOs;
using TmsApi.Application.Interfaces;
using TmsApi.Domain.Entities;

namespace TmsApi.Infrastructure.Persistence;

public class CourseService : ICourseService
{
    private readonly TmsDbContext _context;

    public CourseService(TmsDbContext context)
    {
        _context = context;
    }
public async Task<CourseDto?> GetCourseByCodeAsync(string code, CancellationToken ct)
{
    var course = await _context.Courses
        .AsNoTracking()
        .Include(c => c.Enrollments)
        .FirstOrDefaultAsync(c => c.Code == code, ct);

    if (course == null)
        return null;

    return new CourseDto(
        course.Id,
        course.Code,
        course.Title,
        course.Capacity,
        course.Enrollments.Count);
}

    public async Task<PageResponse<CourseResponse>> GetCoursesAsync(
        PageRequest request,
        CancellationToken ct)
    {
        IQueryable<Course> query = _context.Courses
            .AsNoTracking()
            .Include(c => c.Enrollments);

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var searchTerm = $"%{request.Search}%";
            query = query.Where(c =>
                EF.Functions.ILike(c.Title, searchTerm) ||
                EF.Functions.ILike(c.Code, searchTerm));
        }

        var totalCount = await query.CountAsync(ct);

        query = request.OrderBy?.ToLower() switch
        {
            "code" => request.Descending
                ? query.OrderByDescending(c => c.Code)
                : query.OrderBy(c => c.Code),
            "capacity" => request.Descending
                ? query.OrderByDescending(c => c.Capacity)
                : query.OrderBy(c => c.Capacity),
            _ => request.Descending
                ? query.OrderByDescending(c => c.Title)
                : query.OrderBy(c => c.Title)
        };

        var items = await query
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(c => new CourseResponse
            {
                Id = c.Id,
                Code = c.Code,
                Title = c.Title,
                Capacity = c.Capacity,
                EnrolledCount = c.Enrollments.Count
            })
            .ToListAsync(ct);

        return new PageResponse<CourseResponse>
        {
            Items = items,
            TotalCount = totalCount,
            Page = request.Page,
            PageSize = request.PageSize
        };
    }

    public async Task<IEnumerable<CourseResponse>> GetAllCoursesAsync(CancellationToken ct)
    {
        return await _context.Courses
            .AsNoTracking()
            .Include(c => c.Enrollments)
            .Select(c => new CourseResponse
            {
                Id = c.Id,
                Code = c.Code,
                Title = c.Title,
                Capacity = c.Capacity,
                EnrolledCount = c.Enrollments.Count
            })
            .ToListAsync(ct);
    }

    public async Task<CourseResponse> GetCourseByIdAsync(int id, CancellationToken ct)
    {
        var course = await _context.Courses
            .AsNoTracking()
            .Include(c => c.Enrollments)
            .FirstOrDefaultAsync(c => c.Id == id, ct);

        if (course == null)
            throw new KeyNotFoundException($"Course with ID {id} not found");

        return new CourseResponse
        {
            Id = course.Id,
            Code = course.Code,
            Title = course.Title,
            Capacity = course.Capacity,
            EnrolledCount = course.Enrollments.Count
        };
    }

    public async Task<CourseDetailDto> GetCourseDetailAsync(int id, CancellationToken ct)
    {
        var course = await _context.Courses
            .AsNoTracking()
            .Include(c => c.Enrollments)
            .FirstOrDefaultAsync(c => c.Id == id, ct);

        if (course == null)
            throw new KeyNotFoundException($"Course with ID {id} not found");

        return new CourseDetailDto
        {
            Id = course.Id,
            Code = course.Code,
            Title = course.Title,
            Capacity = course.Capacity,
            EnrolledCount = course.Enrollments.Count
        };
    }

    public async Task<CourseResponse> CreateCourseAsync(CreateCourseRequest request, CancellationToken ct)
    {
        var course = new Course
        {
            Code = request.Code,
            Title = request.Title,
            Capacity = request.Capacity
        };

        await _context.Courses.AddAsync(course, ct);
        await _context.SaveChangesAsync(ct);

        return new CourseResponse
        {
            Id = course.Id,
            Code = course.Code,
            Title = course.Title,
            Capacity = course.Capacity,
            EnrolledCount = 0
        };
    }

    public async Task<bool> CourseCodeExistsAsync(string code, CancellationToken ct)
    {
        return await _context.Courses
            .AnyAsync(c => c.Code == code, ct);
    }

    public async Task<bool> IsCourseFullAsync(int courseId, CancellationToken ct)
    {
        var course = await _context.Courses
            .Include(c => c.Enrollments)
            .FirstOrDefaultAsync(c => c.Id == courseId, ct);

        if (course == null)
            throw new KeyNotFoundException($"Course with ID {courseId} not found");

        return course.Enrollments.Count >= course.Capacity;
    }

    public async Task<bool> IsStudentEnrolledAsync(int studentId, int courseId, CancellationToken ct)
    {
        return await _context.Enrollments
            .AnyAsync(e => e.StudentId == studentId && e.CourseId == courseId, ct);
    }

    public async Task<Enrollment> EnrollStudentAsync(int studentId, int courseId, CancellationToken ct)
    {
        var course = await _context.Courses
            .Include(c => c.Enrollments)
            .FirstOrDefaultAsync(c => c.Id == courseId, ct);

        if (course == null)
            throw new KeyNotFoundException($"Course with ID {courseId} not found");

        if (course.Enrollments.Count >= course.Capacity)
            throw new InvalidOperationException("Course is at full capacity");

        var existingEnrollment = await _context.Enrollments
            .AnyAsync(e => e.StudentId == studentId && e.CourseId == courseId, ct);

        if (existingEnrollment)
            throw new InvalidOperationException("Student is already enrolled in this course");

        var enrollment = new Enrollment
        {
            StudentId = studentId,
            CourseId = courseId,
            EnrolledAt = DateTime.UtcNow
        };

        await _context.Enrollments.AddAsync(enrollment, ct);
        await _context.SaveChangesAsync(ct);

        return enrollment;
    }
}