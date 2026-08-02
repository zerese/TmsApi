using Asp.Versioning;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.AspNetCore.SignalR;
using Scalar.AspNetCore;

using TmsApi.Api.Filters;
using TmsApi.Api.Middleware;
using TmsApi.Application.Behaviors;
using TmsApi.Application.Enrollments.Commands;
using TmsApi.Application.Interfaces;
using TmsApi.Domain.Entities;
using TmsApi.Infrastructure.Persistence;
using TmsApi.Api.ExceptionHandlers;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using TmsApi.Api.RateLimiting;
using TmsApi.Infrastructure.Services;
using System.Threading.Channels;
using TmsApi.Application.Transcripts;
using TmsApi.Infrastructure.Transcripts;


using TmsApi.Api.Hubs;

using TmsApi.Api.Workers;

var builder = WebApplication.CreateBuilder(args);

// ================================================================
// 1. ADD SERVICES
// ================================================================

// Authentication & Authorization
builder.Services.AddAuthentication();
builder.Services.AddAuthorization();

// Add HybridCache
builder.Services.AddHybridCache(options =>
{
    options.DefaultEntryOptions = new HybridCacheEntryOptions
    {
        Expiration = TimeSpan.FromMinutes(10),
        LocalCacheExpiration = TimeSpan.FromMinutes(2)
    };
});

// Register Cached Course Service
builder.Services.AddScoped<CachedCourseService>();

// Controllers with Filters
builder.Services.AddControllers(options =>
{
    options.Filters.Add<AuditLogFilter>();
});

// Problem Details for API errors
builder.Services.AddProblemDetails();

// OpenAPI for Scalar
builder.Services.AddOpenApi();

// Add SignalR
builder.Services.AddSignalR();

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

builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(TmsApi.Infrastructure.Enrollments.Commands.EnrollStudentHandler).Assembly));

builder.Services.AddValidatorsFromAssembly(typeof(EnrollStudentValidator).Assembly);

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

builder.Services.AddScoped<ICourseService, CourseService>();

var connectionString = builder.Configuration.GetConnectionString("TmsDatabase") 
    ?? "Host=localhost;Port=5432;Database=TmsDb;Username=postgres;Password=admin123";

builder.Services.AddDbContext<TmsDbContext>(options =>
    options.UseNpgsql(connectionString)
        .LogTo(Console.WriteLine, LogLevel.Information)
        .EnableSensitiveDataLogging());

// ================================================================
// 6. RATE LIMITING
// ================================================================

builder.Services.AddRateLimiter(options =>
{
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
    {
        var (partitionKey, tier) = ApiKeyResolver.Resolve(httpContext);

        return tier switch
        {
            ApiKeyTier.Paid => RateLimitPartition.GetTokenBucketLimiter(
                $"paid:{partitionKey}",
                _ => new TokenBucketRateLimiterOptions
                {
                    TokenLimit = 200,
                    TokensPerPeriod = 100,
                    ReplenishmentPeriod = TimeSpan.FromSeconds(10),
                    QueueLimit = 0,
                    AutoReplenishment = true
                }),

            ApiKeyTier.Free => RateLimitPartition.GetTokenBucketLimiter(
                $"free:{partitionKey}",
                _ => new TokenBucketRateLimiterOptions
                {
                    TokenLimit = 30,
                    TokensPerPeriod = 10,
                    ReplenishmentPeriod = TimeSpan.FromSeconds(10),
                    QueueLimit = 0,
                    AutoReplenishment = true
                }),

            _ => RateLimitPartition.GetTokenBucketLimiter(
                $"anon:{partitionKey}",
                _ => new TokenBucketRateLimiterOptions
                {
                    TokenLimit = 10,
                    TokensPerPeriod = 5,
                    ReplenishmentPeriod = TimeSpan.FromSeconds(10),
                    QueueLimit = 0,
                    AutoReplenishment = true
                })
        };
    });

    options.AddConcurrencyLimiter("transcripts", opt =>
    {
        opt.PermitLimit = 5;
        opt.QueueLimit = 20;
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
    });

    options.AddTokenBucketLimiter("search", opt =>
    {
        opt.TokenLimit = 10;
        opt.TokensPerPeriod = 5;
        opt.ReplenishmentPeriod = TimeSpan.FromSeconds(10);
        opt.QueueLimit = 2;
    });

    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, ct) =>
    {
        var retryAfter = "10";
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var ts))
            retryAfter = ((int)ts.TotalSeconds).ToString();

        context.HttpContext.Response.Headers.RetryAfter = retryAfter;
        context.HttpContext.Response.ContentType = "application/problem+json";

        await context.HttpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Title = "Rate limit exceeded",
            Detail = $"Too many requests. Retry after {retryAfter} seconds.",
            Status = StatusCodes.Status429TooManyRequests,
            Type = "https://tms.local/errors/rate_limit_exceeded"
        }, ct);
    };
});

// ================================================================
// 7. TRANSCRIPT WORKER SERVICES
// ================================================================

// Register status store (singleton)
builder.Services.AddSingleton<ITranscriptStatusStore, InMemoryTranscriptStatusStore>();

// Register bounded channel for work queue
builder.Services.AddSingleton(Channel.CreateBounded<TranscriptRequest>(
    new BoundedChannelOptions(100)
    {
        FullMode = BoundedChannelFullMode.Wait
    }));

// Register background worker
builder.Services.AddHostedService<TmsApi.Api.Workers.TranscriptWorker>();

// ================================================================
// 8. BUILD THE APP
// ================================================================

var app = builder.Build();

// ================================================================
// 9. MIDDLEWARE
// ================================================================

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

app.UseMiddleware<V1DeprecationMiddleware>();
app.UseExceptionHandler();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

// ================================================================
// 10. SCALAR / OPENAPI
// ================================================================

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

// ================================================================
// 11. SIGNALR HUBS
// ================================================================

app.MapHub<TmsHub>("/hubs/tms");

// ================================================================
// 12. ENDPOINTS
// ================================================================

app.MapGet("/api/assessments/results", () => Results.Ok(new
{
    courseCode = "CS-101",
    studentId = "S-001",
    letterGrade = "A"
})).RequireAuthorization();

app.MapControllers();

// ================================================================
// 13. SEED DATA
// ================================================================

if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var context = scope.ServiceProvider.GetRequiredService<TmsDbContext>();
    await DataSeeder.SeedAsync(context);
}

// ================================================================
// 14. RUN THE APP
// ================================================================

app.Run();