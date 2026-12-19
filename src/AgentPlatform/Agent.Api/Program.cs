using Database.EntityFrameworkCore;
using Dictionaries.Application;
using Dictionaries.Application.Contracts;
using Dictionaries.EntityFrameworkCore;
using Dictionaries.Migrations.PostgreSql;
using Dictionaries.HttpApi;
using BuildingBlocks.AspNetCore.Api;
using BuildingBlocks.AspNetCore.Diagnostics;
using AgentPlatform.Agent.Api;
using Agents.Application;
using Agents.Application.Contracts;
using Agents.EntityFrameworkCore;
using Agents.HttpApi.Endpoints;
using Agents.Migrations.PostgreSql;
using ModelGateway.Application;
using ModelGateway.Application.Contracts;
using ModelGateway.EntityFrameworkCore;
using ModelGateway.HttpApi;
using ModelGateway.Migrations.PostgreSql;
using HealthCheckService = Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckService;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddDictionaryPersistence(new DatabaseRegistration<DictionariesDbContext>
{
    Configuration = builder.Configuration,
    Providers = [new DictionariesPostgreSqlProvider()]
});
builder.Services.AddScoped<IDictionaryAccess, DictionaryAccess>();
builder.Services.AddScoped<IDictionaryAppService, DictionaryAppService>();
builder.Services.AddHealthChecks().AddCheck<AgentsStorageCheck>("agents-storage");
builder.Services.AddHttpContextAccessor();
builder.Services.AddRazorPages().AddApplicationPart(typeof(UsageEndpoints).Assembly);
builder.Services.AddUsagePersistence(new DatabaseRegistration<ModelGatewayDbContext>
{
    Configuration = builder.Configuration,
    Providers = [new ModelGatewayPostgreSqlProvider()]
});
builder.Services.AddScoped<IUsageAccess, UsageAccess>();
builder.Services.AddScoped<IUsageReports, UsageReports>();
builder.Services.AddScoped<IUsageRecorder, UsageRecorder>();
builder.Services.AddScoped<IAgentReadAccess, AgentReadAccess>();
builder.Services.AddAgentsApplication()
    .AddAgentsPersistence(new DatabaseRegistration<AgentsDbContext>
    {
        Configuration = builder.Configuration,
        Providers = [new AgentsPostgreSqlProvider()]
    });

var app = builder.Build();

app.UseMiddleware<RequestIdMiddleware>();
app.UseExceptionHandler();
app.MapRazorPages();

// 存活探针返回服务名、版本与 UTC 时间，不访问业务数据库。
app.MapGet("/health/live", (HttpContext context) =>
    Results.Ok(new ApiResponse<HealthStatus>
    {
        Code = 0,
        Message = "success",
        Data = new HealthStatus
        {
            Service = "agent-api",
            Status = "live",
            UtcTime = DateTimeOffset.UtcNow,
            Version = "0.1.0"
        },
        RequestId = RequestIdMiddleware.GetRequestId(context)
    }));

// 就绪探针检查智能体表是否可读，未配置连接或检查失败时返回 503。
app.MapGet("/health/ready", async (HealthCheckService checks, CancellationToken cancellationToken) =>
    (await checks.CheckHealthAsync(cancellationToken)).Status == Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Healthy
        ? Results.Ok(new { status = "ready" })
        : Results.Json(new { status = "unavailable" }, statusCode: 503));

var api = app.MapGroup("/api/v1");

api.MapAgentEndpoints();
api.MapDictionaryEndpoints();
api.MapUsageEndpoints();

// 工作流列表占位接口，尚未接入授权和持久化，固定返回空列表。
api.MapGet("/workflows", (HttpContext context) =>
    Results.Ok(new ApiResponse<IReadOnlyList<object>>
    {
        Code = 0,
        Message = "success",
        Data = Array.Empty<object>(),
        RequestId = RequestIdMiddleware.GetRequestId(context)
    }));

// 列出宿主规划的模块名称，列表不代表各模块均已上线。
api.MapGet("/platform", (HttpContext context) =>
    Results.Ok(new ApiResponse<object>
    {
        Code = 0,
        Message = "success",
        Data = new
        {
            name = "agent-platform",
            status = "skeleton",
            modules = new[] { "dictionaries", "model", "agent", "workflow", "knowledge", "tool", "publish", "runtime" }
        },
        RequestId = RequestIdMiddleware.GetRequestId(context)
    }));

app.Run();

/// <summary>智能体管理 API 入口，供集成测试定位宿主。</summary>
public partial class Program;
