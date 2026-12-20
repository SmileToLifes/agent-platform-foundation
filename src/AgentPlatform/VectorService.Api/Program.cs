using BuildingBlocks.AspNetCore;
using AgentPlatform.VectorService.Api.Endpoints;
using AgentPlatform.VectorService.Api.Adapters;
using BuildingBlocks.AspNetCore.Api;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddProblemDetails();
builder.AddPlatformControllers();
builder.Services.AddSingleton<IVectorStoreAdapter, InMemoryVectorStore>();

var app = builder.Build();
app.UseMiddleware<RequestIdMiddleware>();
app.UseExceptionHandler();
app.MapControllers();
app.MapHealthEndpoints();

app.Run();

/// <summary>内部向量服务 API 入口，供集成测试定位宿主。</summary>
public partial class Program;
