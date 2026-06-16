using Microsoft.Extensions.Options;

namespace TmsApi;

public class EnrollmentService : IEnrollmentService
{
    private readonly DatabaseOptions _dbOptions;
    private readonly ILogger<EnrollmentService> _logger;

    public EnrollmentService(IOptions<DatabaseOptions> dbOptions, ILogger<EnrollmentService> logger)
    {
        _dbOptions = dbOptions.Value;
        _logger = logger;
    }

    public async Task<bool> ProcessEnrollmentAsync(string studentId, string courseCode)
    {
        _logger.LogInformation(
            "Processing enrollment for {StudentId} in {CourseCode}",
            studentId,
            courseCode
        );
        
        _logger.LogDebug("Database timeout configured to {Timeout} seconds", _dbOptions.Timeout);
        
        if (string.IsNullOrEmpty(studentId))
        {
            _logger.LogWarning("StudentId is null or empty");
            throw new ArgumentException("StudentId is required", nameof(studentId));
        }
        
        if (string.IsNullOrEmpty(courseCode))
        {
            _logger.LogWarning("CourseCode is null or empty");
            throw new ArgumentException("CourseCode is required", nameof(courseCode));
        }
        
        // Simulate enrollment logic
        await Task.Delay(100);
        
        _logger.LogInformation(
            "Enrollment successful for {StudentId} in {CourseCode}",
            studentId,
            courseCode
        );
        
        return true;
    }
}