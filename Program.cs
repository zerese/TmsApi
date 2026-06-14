using System.ComponentModel.DataAnnotations;

var builder = WebApplication.CreateBuilder(args);

// Add required services
builder.Services.AddAuthentication();
builder.Services.AddAuthorization();

// Register services for DI
builder.Services.AddSingleton<EnrollmentWorker>();
builder.Services.AddScoped<IEnrollmentService, EnrollmentService>();

// Add host validation to catch captive dependencies early
builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateScopes = true;
    options.ValidateOnBuild = true;
});

// Options Pattern with Validation
builder.Services.AddOptions<PaymentOptions>()
    .BindConfiguration("Payments")
    .ValidateDataAnnotations()
    .ValidateOnStart();

var app = builder.Build();

// ===== FIXED MIDDLEWARE PIPELINE =====
app.UseMiddleware<RequestLoggingMiddleware>();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

// ===== Endpoints =====
app.MapGet("/api/assessments/results", () => Results.Ok(new 
{ 
    courseCode = "CS-101", 
    studentId = "S-001", 
    letterGrade = "A" 
}))
.RequireAuthorization();

app.MapGet("/api/enrollments/worker-smoke", (EnrollmentWorker worker) =>
{
    worker.ProcessBatch();
    return Results.Ok(new { message = "processed", timestamp = DateTime.UtcNow });
});

app.Run();

// Options Class
public class PaymentOptions
{
    [Required(ErrorMessage = "GatewayUrl is required")]
    public required string GatewayUrl { get; init; }
    
    [Range(100, 100000, ErrorMessage = "MaxDepositBirr must be between 100 and 100000")]
    public decimal MaxDepositBirr { get; init; } = 10000;
}