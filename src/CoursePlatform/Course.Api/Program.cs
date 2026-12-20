using BuildingBlocks.AspNetCore;
using AgentPlatform.Course.Api.Endpoints;
using BuildingBlocks.AspNetCore.Api;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddProblemDetails();
builder.AddPlatformControllers();
builder.Services.AddHealthChecks();

var app = builder.Build();
app.UseMiddleware<RequestIdMiddleware>();
app.UseExceptionHandler();
app.MapControllers();
app.MapHealthEndpoints();

app.Run();

/// <summary>课程资源管理 API 入口，供集成测试定位宿主。</summary>
public partial class Program;
