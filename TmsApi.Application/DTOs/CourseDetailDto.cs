using TmsApi.Domain.Entities;

namespace TmsApi.Application.DTOs;

public class CourseDetailDto
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public int EnrolledCount { get; set; }
    public List<LinkDto> Links { get; set; } = new();
}