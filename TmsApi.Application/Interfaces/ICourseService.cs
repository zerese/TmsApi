using TmsApi.Application.DTOs;
using TmsApi.Domain.Entities;

namespace TmsApi.Application.Interfaces;

public interface ICourseService
{
    Task<PageResponse<CourseResponse>> GetCoursesAsync(PageRequest request, CancellationToken ct);
    Task<IEnumerable<CourseResponse>> GetAllCoursesAsync(CancellationToken ct);
    Task<CourseResponse> GetCourseByIdAsync(int id, CancellationToken ct);
    Task<CourseDetailDto> GetCourseDetailAsync(int id, CancellationToken ct);
    Task<CourseResponse> CreateCourseAsync(CreateCourseRequest request, CancellationToken ct);
    Task<bool> CourseCodeExistsAsync(string code, CancellationToken ct);
    Task<bool> IsCourseFullAsync(int courseId, CancellationToken ct);
    Task<bool> IsStudentEnrolledAsync(int studentId, int courseId, CancellationToken ct);
    Task<Enrollment> EnrollStudentAsync(int studentId, int courseId, CancellationToken ct);
    Task<CourseDto?> GetCourseByCodeAsync(string code, CancellationToken ct);
}