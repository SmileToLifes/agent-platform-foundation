using AgentPlatform.BuildingBlocks.Api;
using AgentPlatform.BuildingBlocks.Diagnostics;
using AgentPlatform.BuildingBlocks.Vector;
using AgentPlatform.VectorService.Api;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddProblemDetails();
builder.Services.AddSingleton<IVectorStoreAdapter, InMemoryVectorStore>();

var app = builder.Build();
app.UseMiddleware<RequestIdMiddleware>();
app.UseExceptionHandler();

app.MapGet("/health/live", (HttpContext context) =>
    Results.Ok(ApiResponse<HealthStatus>.Success(
        new HealthStatus("vector-service", "live", DateTimeOffset.UtcNow, "0.1.0"),
        RequestIdMiddleware.GetRequestId(context))));

var vectors = app.MapGroup("/internal/vector/v1");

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

public sealed record DeleteVectorsRequest(IReadOnlyList<string> VectorIds);
public partial class Program;
