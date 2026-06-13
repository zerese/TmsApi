var builder = WebApplication.CreateBuilder(args);

builder.Services.AddAuthentication();
builder.Services.AddAuthorization();

var app = builder.Build();

// Register middleware in correct order
app.UseMiddleware<RequestLoggingMiddleware>();  // 1st - Logging
app.UseExceptionHandler();                       // 2nd - Error handling
app.UseRouting();                                // 3rd - Routing
app.UseAuthentication();                         // 4th - Auth
app.UseAuthorization();                          // 5th - Auth

// Map the protected endpoint
app.MapGet("/api/assessments/results", () => Results.Ok(new 
{ 
    courseCode = "CS-101", 
    studentId = "S-001", 
    letterGrade = "A" 
}))
.RequireAuthorization();

app.Run();