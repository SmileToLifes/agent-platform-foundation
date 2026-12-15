using AgentPlatform.BuildingBlocks.Api;
using AgentPlatform.BuildingBlocks.Diagnostics;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();

var app = builder.Build();
app.UseMiddleware<RequestIdMiddleware>();
app.UseExceptionHandler();

app.MapGet("/health/live", (HttpContext context) =>
    Results.Ok(ApiResponse<HealthStatus>.Success(
        new HealthStatus("course-api", "live", DateTimeOffset.UtcNow, "0.1.0"),
        RequestIdMiddleware.GetRequestId(context))));

var api = app.MapGroup("/api/v1");
api.MapGet("/courses", (HttpContext context) =>
    Results.Ok(ApiResponse<IReadOnlyList<object>>.Success(
        Array.Empty<object>(),
        RequestIdMiddleware.GetRequestId(context))));

api.MapGet("/resources", (HttpContext context) =>
    Results.Ok(ApiResponse<IReadOnlyList<object>>.Success(
        Array.Empty<object>(),
        RequestIdMiddleware.GetRequestId(context))));

api.MapGet("/platform", (HttpContext context) =>
    Results.Ok(ApiResponse<object>.Success(new
    {
        name = "course-platform",
        status = "skeleton",
        modules = new[] { "course", "resource", "review", "learning", "statistics", "integration" }
    }, RequestIdMiddleware.GetRequestId(context))));

app.Run();

public partial class Program;
