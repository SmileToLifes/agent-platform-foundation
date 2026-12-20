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
builder.AddPlatformControllers()
    .AddAgentsHttpApi()
    .AddDictionariesHttpApi()
    .AddModelGatewayHttpApi();
builder.Services.AddAgentApiServices(builder.Configuration);
builder.Services.AddHealthChecks().AddCheck<AgentsStorageCheck>("agents-storage");
builder.Services.AddRazorPages().AddApplicationPart(typeof(ModelUsageController).Assembly);

var app = builder.Build();

app.UseMiddleware<RequestIdMiddleware>();
app.UseExceptionHandler();
app.MapRazorPages();
app.MapControllers();
app.MapHealthEndpoints();

app.Run();

/// <summary>智能体管理 API 入口，供集成测试定位宿主。</summary>
public partial class Program;
