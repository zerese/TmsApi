using Asp.Versioning;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using TmsApi.Api.Filters;
using TmsApi.Api.Middleware;
using TmsApi.Application.Behaviors;
using TmsApi.Application.Enrollments.Commands;
using TmsApi.Application.Interfaces;
using TmsApi.Domain.Entities;
using TmsApi.Infrastructure.Persistence;
using TmsApi.Api.ExceptionHandlers;

var builder = WebApplication.CreateBuilder(args);

// ================================================================
// 1. ADD SERVICES
// ================================================================

// Authentication & Authorization
builder.Services.AddAuthentication();
builder.Services.AddAuthorization();

// Controllers with Filters
builder.Services.AddControllers(options =>
{
    options.Filters.Add<AuditLogFilter>();
});

// Problem Details for API errors
builder.Services.AddProblemDetails();

// OpenAPI for Scalar
builder.Services.AddOpenApi();

// ================================================================
// 2. API VERSIONING
// ================================================================

builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true;
    options.ApiVersionReader = new UrlSegmentApiVersionReader();
})
.AddApiExplorer(options =>
{
    options.GroupNameFormat = "'v'VVV";
    options.SubstituteApiVersionInUrl = true;
});

// ================================================================
// 3. MEDIATR & CQRS
// ================================================================

// Register MediatR handlers from Application layer
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(TmsApi.Infrastructure.Enrollments.Commands.EnrollStudentHandler).Assembly));
// Register FluentValidation validators
builder.Services.AddValidatorsFromAssembly(typeof(EnrollStudentValidator).Assembly);

// Register Pipeline Behaviors (ORDER MATTERS!)
// LoggingBehavior FIRST so it wraps ValidationBehavior
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
builder.Services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

// ================================================================
// 4. EXCEPTION HANDLING
// ================================================================

builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

// ================================================================
// 5. DATABASE & SERVICES
// ================================================================

// Register Services
builder.Services.AddScoped<ICourseService, CourseService>();

// Connection String
var connectionString = builder.Configuration.GetConnectionString("TmsDatabase") 
    ?? "Host=localhost;Port=5432;Database=TmsDb;Username=postgres;Password=admin123";

// Register DbContext
builder.Services.AddDbContext<TmsDbContext>(options =>
    options.UseNpgsql(connectionString)
        .LogTo(Console.WriteLine, LogLevel.Information)
        .EnableSensitiveDataLogging());

// ================================================================
// 6. BUILD THE APP
// ================================================================

var app = builder.Build();

// ================================================================
// 7. MIDDLEWARE (ORDER MATTERS!)
// ================================================================

// 7.1 - Correlation ID Middleware (First - wraps everything)
app.Use(async (context, next) =>
{
    var correlationId = Guid.NewGuid().ToString("N")[..8];
    context.Response.Headers["X-Correlation-Id"] = correlationId;
    var stopwatch = System.Diagnostics.Stopwatch.StartNew();

    Console.WriteLine($"Request started: {context.Request.Method} {context.Request.Path} | CorrelationId: {correlationId}");

    await next();

    stopwatch.Stop();
    Console.WriteLine($"Request finished: {context.Request.Method} {context.Request.Path} responded {context.Response.StatusCode} in {stopwatch.ElapsedMilliseconds}ms | CorrelationId: {correlationId}");
});

// 7.2 - V1 Deprecation Middleware (Sets deprecation headers for V1)
app.UseMiddleware<V1DeprecationMiddleware>();

// 7.3 - Exception Handler (Catches all exceptions)
app.UseExceptionHandler();

// 7.4 - Routing
app.UseRouting();

// 7.5 - Authentication & Authorization
app.UseAuthentication();
app.UseAuthorization();

// ================================================================
// 8. SCALAR / OPENAPI (Development only)
// ================================================================

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

// ================================================================
// 9. ENDPOINTS
// ================================================================

// Protected endpoint (from M4)
app.MapGet("/api/assessments/results", () => Results.Ok(new
{
    courseCode = "CS-101",
    studentId = "S-001",
    letterGrade = "A"
})).RequireAuthorization();

// Map Controllers (V1, V2, etc.)
app.MapControllers();

// ================================================================
// 10. SEED DATA (Development only)
// ================================================================

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var context = scope.ServiceProvider.GetRequiredService<TmsDbContext>();
    await DataSeeder.SeedAsync(context);
}

// ================================================================
// 11. RUN THE APP
// ================================================================

app.Run();