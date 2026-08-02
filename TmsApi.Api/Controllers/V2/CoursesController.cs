using Microsoft.AspNetCore.Mvc;
using TmsApi.Application.DTOs;
using TmsApi.Application.Interfaces;
using TmsApi.Application.Utilities;

namespace TmsApi.Api.Controllers.V2;

[ApiController]
[Route("api/v2/courses")]
public class CoursesController : ControllerBase
{
    private readonly ICourseService _courseService;

    public CoursesController(ICourseService courseService)
    {
        _courseService = courseService;
    }

    [HttpGet]
    public async Task<IActionResult> GetCourses(
        [FromQuery] string? fields,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        // Use PageRequest instead of separate parameters
        var request = new PageRequest { Page = page, PageSize = pageSize };
        var courses = await _courseService.GetCoursesAsync(request, ct);

        var shaped = courses.Items.ShapeData(fields, CourseDtoFields.Allowed);

        var links = new List<LinkDto>
        {
            new(Url.Action(nameof(GetCourses), new { page = courses.Page, fields })!, "self", "GET")
        };

        if (courses.HasNext)
            links.Add(new(Url.Action(nameof(GetCourses), new { page = courses.Page + 1, fields })!, "next", "GET"));

        if (courses.HasPrevious)
            links.Add(new(Url.Action(nameof(GetCourses), new { page = courses.Page - 1, fields })!, "prev", "GET"));

        return Ok(new
        {
            Data = shaped,
            Meta = new
            {
                courses.TotalCount,
                courses.Page,
                courses.TotalPages,
                courses.HasNext,
                courses.HasPrevious
            },
            Links = links
        });
    }

    [HttpGet("{code}")]
    public async Task<IActionResult> GetCourse(string code, CancellationToken ct)
    {
        var course = await _courseService.GetCourseByCodeAsync(code, ct);

        if (course is null)
            return NotFound();

        return Ok(new
        {
            Data = course,
            Links = new[]
            {
                new LinkDto(Url.Action(nameof(GetCourse), new { code })!, "self", "GET"),
                new LinkDto(Url.Action("Enroll", "Enrollments", new { courseCode = code })!,
                    "enroll", "POST")
            }
        });
    }
}