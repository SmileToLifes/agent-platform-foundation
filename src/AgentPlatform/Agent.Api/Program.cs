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
        new HealthStatus("agent-api", "live", DateTimeOffset.UtcNow, "0.1.0"),
        RequestIdMiddleware.GetRequestId(context))));

app.MapGet("/health/ready", () => Results.Ok(new { status = "ready" }));

var api = app.MapGroup("/api/v1");

api.MapGet("/agents", (HttpContext context) =>
    Results.Ok(ApiResponse<IReadOnlyList<object>>.Success(
        Array.Empty<object>(),
        RequestIdMiddleware.GetRequestId(context))));

api.MapGet("/workflows", (HttpContext context) =>
    Results.Ok(ApiResponse<IReadOnlyList<object>>.Success(
        Array.Empty<object>(),
        RequestIdMiddleware.GetRequestId(context))));

api.MapGet("/platform", (HttpContext context) =>
    Results.Ok(ApiResponse<object>.Success(new
    {
        name = "agent-platform",
        status = "skeleton",
        modules = new[] { "model", "agent", "workflow", "knowledge", "tool", "publish", "runtime" }
    }, RequestIdMiddleware.GetRequestId(context))));

app.Run();

public partial class Program;
