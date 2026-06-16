using Microsoft.AspNetCore.Mvc;

namespace TmsApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class EnrollmentController : ControllerBase
{
    private readonly EnrollmentService _enrollmentService;
    private readonly ILogger<EnrollmentController> _logger;

    public EnrollmentController(
        EnrollmentService enrollmentService,
        ILogger<EnrollmentController> logger)
    {
        _enrollmentService = enrollmentService;
        _logger = logger;
    }

    [HttpPost("enroll")]
    public async Task<IActionResult> EnrollStudent([FromBody] EnrollmentRequest request)
    {
        _logger.LogInformation(
            "Enrollment API called for {StudentId} in {CourseCode}",
            request.StudentId,
            request.CourseCode
        );

        try
        {
            var result = await _enrollmentService.ProcessEnrollmentAsync(
                request.StudentId,
                request.CourseCode
            );

            return Ok(new { Success = result, Message = "Enrollment processed" });
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(
                ex,
                "Invalid enrollment request for {StudentId} in {CourseCode}",
                request.StudentId,
                request.CourseCode
            );
            return BadRequest(new { Error = ex.Message });
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Enrollment API error for {StudentId} in {CourseCode}",
                request.StudentId,
                request.CourseCode
            );
            return StatusCode(500, new { Error = "Internal server error" });
        }
    }
}

public class EnrollmentRequest
{
    public string StudentId { get; set; } = string.Empty;
    public string CourseCode { get; set; } = string.Empty;
}