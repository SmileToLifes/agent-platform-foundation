using Identity.HttpApi;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using BuildingBlocks.AspNetCore;
using AgentPlatform.Agent.Api;
using AgentPlatform.Agent.Api.Endpoints;
using Agents.EntityFrameworkCore.HealthChecks;
using BuildingBlocks.AspNetCore.Api;
using Agents.HttpApi;
using Dictionaries.HttpApi;
using ModelGateway.HttpApi;
using ModelGateway.HttpApi.Controllers;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
// 限制同一来源的认证请求，代理部署时只允许可信反向代理提供来源地址。
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;
    options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 40, Window = TimeSpan.FromMinutes(1) }));
});
builder.AddPlatformControllers()
    .AddIdentityHttpApi()
    .AddAgentsHttpApi()
    .AddDictionariesHttpApi()
    .AddModelGatewayHttpApi();
builder.Services.AddAgentApiServices(builder.Configuration);
builder.Services.AddHealthChecks().AddCheck<AgentsStorageCheck>("agents-storage");
builder.Services.AddRazorPages().AddApplicationPart(typeof(ModelUsageController).Assembly);

var app = builder.Build();

app.UseMiddleware<RequestIdMiddleware>();
app.UseExceptionHandler();
app.UseRateLimiter();
app.UseAuthentication();
app.MapRazorPages();
app.MapControllers();
app.MapHealthEndpoints();

app.Run();

/// <summary>智能体管理 API 入口，供集成测试定位宿主。</summary>
public partial class Program;
