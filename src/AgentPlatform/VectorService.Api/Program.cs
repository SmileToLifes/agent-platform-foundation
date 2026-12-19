using BuildingBlocks.AspNetCore.Api;
using BuildingBlocks.AspNetCore.Diagnostics;
using VectorService.Contracts;
using AgentPlatform.VectorService.Api;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddProblemDetails();
builder.Services.AddSingleton<IVectorStoreAdapter, InMemoryVectorStore>();

var app = builder.Build();
app.UseMiddleware<RequestIdMiddleware>();
app.UseExceptionHandler();

// 存活探针返回服务名、版本与 UTC 时间，不访问业务数据库。
app.MapGet("/health/live", (HttpContext context) =>
    Results.Ok(new ApiResponse<HealthStatus>
    {
        Code = 0,
        Message = "success",
        Data = new HealthStatus
        {
            Service = "vector-service",
            Status = "live",
            UtcTime = DateTimeOffset.UtcNow,
            Version = "0.1.0"
        },
        RequestId = RequestIdMiddleware.GetRequestId(context)
    }));

// 仅用于内部联调。当前路由组尚未接入服务身份认证和工作空间授权。
var vectors = app.MapGroup("/internal/vector/v1");

// 按逻辑编码创建索引并返回索引描述。内存实现遇到重复编码时沿用原配置。
vectors.MapPost("/indexes", async (
    CreateVectorIndexRequest request,
    IVectorStoreAdapter store,
    HttpContext context,
    CancellationToken cancellationToken) =>
{
    var response = await store.CreateIndexAsync(request, cancellationToken);
    return Results.Ok(new ApiResponse<VectorIndexResponse>
    {
        Code = 0,
        Message = "success",
        Data = response,
        RequestId = RequestIdMiddleware.GetRequestId(context)
    });
});

// 按逻辑编码查询索引描述，找不到时返回 HTTP 404 和业务码 40401。
vectors.MapGet("/indexes/{indexCode}", async (
    string indexCode,
    IVectorStoreAdapter store,
    HttpContext context,
    CancellationToken cancellationToken) =>
{
    var response = await store.GetIndexAsync(new GetVectorIndexRequest { IndexCode = indexCode }, cancellationToken);
    return response is null
        ? Results.NotFound(new ApiResponse<ErrorData>
        {
            Code = 40401,
            Message = "vector index not found",
            RequestId = RequestIdMiddleware.GetRequestId(context)
        })
        : Results.Ok(new ApiResponse<VectorIndexResponse>
        {
            Code = 0,
            Message = "success",
            Data = response,
            RequestId = RequestIdMiddleware.GetRequestId(context)
        });
});

// 按向量标识逐条写入并返回提交条数。维度不符会中止本批后续写入。
vectors.MapPost("/indexes/{indexCode}/vectors:upsert", async (
    string indexCode,
    VectorUpsertRequest request,
    IVectorStoreAdapter store,
    HttpContext context,
    CancellationToken cancellationToken) =>
{
    await store.UpsertAsync(new UpsertVectorsRequest { IndexCode = indexCode, Request = request }, cancellationToken);
    return Results.Ok(new ApiResponse<object>
    {
        Code = 0,
        Message = "success",
        Data = new { count = request.Items.Count },
        RequestId = RequestIdMiddleware.GetRequestId(context)
    });
});

// 按元数据过滤并计算相似度，返回分段标识和得分，维度必须与索引一致。
vectors.MapPost("/indexes/{indexCode}/vectors:query", async (
    string indexCode,
    VectorQueryRequest request,
    IVectorStoreAdapter store,
    HttpContext context,
    CancellationToken cancellationToken) =>
{
    var result = await store.QueryAsync(new SearchVectorsRequest { IndexCode = indexCode, Request = request }, cancellationToken);
    return Results.Ok(new ApiResponse<IReadOnlyList<VectorQueryHit>>
    {
        Code = 0,
        Message = "success",
        Data = result,
        RequestId = RequestIdMiddleware.GetRequestId(context)
    });
});

// 按标识列表删除向量，返回实际删除数量，忽略不存在的标识。
vectors.MapPost("/indexes/{indexCode}/vectors:delete", async (
    string indexCode,
    DeleteVectorsRequest request,
    IVectorStoreAdapter store,
    HttpContext context,
    CancellationToken cancellationToken) =>
{
    var count = await store.DeleteAsync(new RemoveVectorsRequest { IndexCode = indexCode, VectorIds = request.VectorIds }, cancellationToken);
    return Results.Ok(new ApiResponse<object>
    {
        Code = 0,
        Message = "success",
        Data = new { count },
        RequestId = RequestIdMiddleware.GetRequestId(context)
    });
});

app.Run();

/// <summary>内部向量服务 API 入口，供集成测试定位宿主。</summary>
public partial class Program;
