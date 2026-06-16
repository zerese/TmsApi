using TmsApi;

var builder = WebApplication.CreateBuilder(args);

// ========== 1. ADD SERVICES ==========

// Add controllers
builder.Services.AddControllers();

// Add authentication and authorization
builder.Services.AddAuthentication();
builder.Services.AddAuthorization();

// ========== 2. OPTIONS PATTERN ==========
// Bind DatabaseOptions from appsettings.json
builder.Services.AddOptions<DatabaseOptions>()
    .BindConfiguration(DatabaseOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();  // Fail at startup if config is invalid

// ========== 3. REGISTER SERVICES ==========
builder.Services.AddScoped<EnrollmentService>();

// ========== 4. CONFIGURE LOGGING ==========
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

var app = builder.Build();

// ========== 5. MIDDLEWARE ORDER ==========
// 1. Request Logging Middleware (with Correlation ID)
app.UseMiddleware<RequestLoggingMiddleware>();

// 2. Exception Handler
app.UseExceptionHandler();

// 3. Routing
app.UseRouting();

// 4. Authentication & Authorization
app.UseAuthentication();
app.UseAuthorization();

// 5. Map endpoints
app.MapGet("/api/assessments/results", () => Results.Ok(new
{
    courseCode = "CS-101",
    studentId = "S-001",
    letterGrade = "A"
})).RequireAuthorization();

app.MapControllers();

app.Run();