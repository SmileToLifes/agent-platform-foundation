using BuildingBlocks.AspNetCore.Api;
using BuildingBlocks.AspNetCore.Diagnostics;
using AgentPlatform.Agent.Api;
using Agents.Application;
using Agents.Application.Contracts;
using Agents.EntityFrameworkCore;
using Agents.HttpApi.Endpoints;
using Agents.Migrations.PostgreSql;
using HealthCheckService = Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckService;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks().AddCheck<AgentsStorageCheck>("agents-storage");
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IAgentReadAccess, AgentReadAccess>();
builder.Services.AddAgentsApplication()
    .AddAgentsPersistence(builder.Configuration, new AgentsPostgreSqlProvider());

var app = builder.Build();

app.UseMiddleware<RequestIdMiddleware>();
app.UseExceptionHandler();

// 存活探针返回服务名、版本与 UTC 时间，不访问业务数据库。
app.MapGet("/health/live", (HttpContext context) =>
    Results.Ok(ApiResponse<HealthStatus>.Success(
        new HealthStatus("agent-api", "live", DateTimeOffset.UtcNow, "0.1.0"),
        RequestIdMiddleware.GetRequestId(context))));

// 就绪探针检查智能体表是否可读，未配置连接或检查失败时返回 503。
app.MapGet("/health/ready", async (HealthCheckService checks, CancellationToken ct) =>
    (await checks.CheckHealthAsync(ct)).Status == Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Healthy
        ? Results.Ok(new { status = "ready" })
        : Results.Json(new { status = "unavailable" }, statusCode: 503));

var api = app.MapGroup("/api/v1");

api.MapAgentEndpoints();

// 工作流列表占位接口，尚未接入授权和持久化，固定返回空列表。
api.MapGet("/workflows", (HttpContext context) =>
    Results.Ok(ApiResponse<IReadOnlyList<object>>.Success(
        Array.Empty<object>(),
        RequestIdMiddleware.GetRequestId(context))));

// 列出宿主规划的模块名称，列表不代表各模块均已上线。
api.MapGet("/platform", (HttpContext context) =>
    Results.Ok(ApiResponse<object>.Success(new
    {
        name = "agent-platform",
        status = "skeleton",
        modules = new[] { "model", "agent", "workflow", "knowledge", "tool", "publish", "runtime" }
    }, RequestIdMiddleware.GetRequestId(context))));

app.Run();

/// <summary>智能体管理 API 入口，供集成测试定位宿主。</summary>
public partial class Program;
