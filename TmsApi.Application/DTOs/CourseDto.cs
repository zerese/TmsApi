namespace TmsApi.Application.DTOs;

public class CourseDto
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public int EnrolledCount { get; set; }

    public CourseDto() { }

    public CourseDto(int id, string title, string code, int capacity, int enrolledCount)
    {
        Id = id;
        Title = title;
        Code = code;
        Capacity = capacity;
        EnrolledCount = enrolledCount;
    }
}