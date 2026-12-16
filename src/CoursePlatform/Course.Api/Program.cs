using BuildingBlocks.AspNetCore.Api;
using BuildingBlocks.AspNetCore.Diagnostics;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();

var app = builder.Build();
app.UseMiddleware<RequestIdMiddleware>();
app.UseExceptionHandler();

// 存活探针返回服务名、版本与 UTC 时间，不访问业务数据库。
app.MapGet("/health/live", (HttpContext context) =>
    Results.Ok(ApiResponse<HealthStatus>.Success(
        new HealthStatus("course-api", "live", DateTimeOffset.UtcNow, "0.1.0"),
        RequestIdMiddleware.GetRequestId(context))));

var api = app.MapGroup("/api/v1");
// 课程列表占位接口，尚未接入发布范围校验，固定返回空列表。
api.MapGet("/courses", (HttpContext context) =>
    Results.Ok(ApiResponse<IReadOnlyList<object>>.Success(
        Array.Empty<object>(),
        RequestIdMiddleware.GetRequestId(context))));

// 课程资源列表占位接口，尚未开放文件访问，固定返回空列表。
api.MapGet("/resources", (HttpContext context) =>
    Results.Ok(ApiResponse<IReadOnlyList<object>>.Success(
        Array.Empty<object>(),
        RequestIdMiddleware.GetRequestId(context))));

// 列出宿主规划的模块名称，列表不代表各模块均已上线。
api.MapGet("/platform", (HttpContext context) =>
    Results.Ok(ApiResponse<object>.Success(new
    {
        name = "course-platform",
        status = "skeleton",
        modules = new[] { "course", "resource", "review", "learning", "statistics", "integration" }
    }, RequestIdMiddleware.GetRequestId(context))));

app.Run();

/// <summary>课程资源管理 API 入口，供集成测试定位宿主。</summary>
public partial class Program;
