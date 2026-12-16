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
    Results.Ok(ApiResponse<HealthStatus>.Success(
        new HealthStatus("vector-service", "live", DateTimeOffset.UtcNow, "0.1.0"),
        RequestIdMiddleware.GetRequestId(context))));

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
    return Results.Ok(ApiResponse<VectorIndexResponse>.Success(
        response,
        RequestIdMiddleware.GetRequestId(context)));
});

// 按逻辑编码查询索引描述，找不到时返回 HTTP 404 和业务码 40401。
vectors.MapGet("/indexes/{indexCode}", async (
    string indexCode,
    IVectorStoreAdapter store,
    HttpContext context,
    CancellationToken cancellationToken) =>
{
    var response = await store.GetIndexAsync(indexCode, cancellationToken);
    return response is null
        ? Results.NotFound(ApiResponse<ErrorData>.Failure(
            40401,
            "vector index not found",
            RequestIdMiddleware.GetRequestId(context)))
        : Results.Ok(ApiResponse<VectorIndexResponse>.Success(
            response,
            RequestIdMiddleware.GetRequestId(context)));
});

// 按向量标识逐条写入并返回提交条数。维度不符会中止本批后续写入。
vectors.MapPost("/indexes/{indexCode}/vectors:upsert", async (
    string indexCode,
    VectorUpsertRequest request,
    IVectorStoreAdapter store,
    HttpContext context,
    CancellationToken cancellationToken) =>
{
    await store.UpsertAsync(indexCode, request, cancellationToken);
    return Results.Ok(ApiResponse<object>.Success(
        new { count = request.Items.Count },
        RequestIdMiddleware.GetRequestId(context)));
});

// 按元数据过滤并计算相似度，返回分段标识和得分，维度必须与索引一致。
vectors.MapPost("/indexes/{indexCode}/vectors:query", async (
    string indexCode,
    VectorQueryRequest request,
    IVectorStoreAdapter store,
    HttpContext context,
    CancellationToken cancellationToken) =>
{
    var result = await store.QueryAsync(indexCode, request, cancellationToken);
    return Results.Ok(ApiResponse<IReadOnlyList<VectorQueryHit>>.Success(
        result,
        RequestIdMiddleware.GetRequestId(context)));
});

// 按标识列表删除向量，返回实际删除数量，忽略不存在的标识。
vectors.MapPost("/indexes/{indexCode}/vectors:delete", async (
    string indexCode,
    DeleteVectorsRequest request,
    IVectorStoreAdapter store,
    HttpContext context,
    CancellationToken cancellationToken) =>
{
    var count = await store.DeleteAsync(indexCode, request.VectorIds, cancellationToken);
    return Results.Ok(ApiResponse<object>.Success(
        new { count },
        RequestIdMiddleware.GetRequestId(context)));
});

app.Run();

/// <summary>内部向量服务 API 入口，供集成测试定位宿主。</summary>
public partial class Program;
