using System.Diagnostics;

public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        string correlationId = Guid.NewGuid().ToString("N")[..8];
        context.Response.Headers["X-Correlation-Id"] = correlationId;
        var stopwatch = Stopwatch.StartNew();
        
        _logger.LogInformation("Request {Method} {Path} started with CorrelationId: {CorrelationId}", 
            context.Request.Method, context.Request.Path, correlationId);
        
        await _next(context);
        
        stopwatch.Stop();
        _logger.LogInformation("Request {Method} {Path} finished with StatusCode: {StatusCode}, Elapsed: {Elapsed}ms, CorrelationId: {CorrelationId}", 
            context.Request.Method, context.Request.Path, context.Response.StatusCode, 
            stopwatch.ElapsedMilliseconds, correlationId);
    }
}