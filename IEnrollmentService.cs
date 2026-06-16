namespace TmsApi;

public interface IEnrollmentService
{
    Task<bool> ProcessEnrollmentAsync(string studentId, string courseCode);
}