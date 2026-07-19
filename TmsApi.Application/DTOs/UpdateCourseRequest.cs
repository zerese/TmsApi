namespace TmsApi.Application.DTOs;

public class UpdateCourseRequest
{
    public required string Code { get; set; }
    public required string Title { get; set; }
    public int Capacity { get; set; } = 30;
}