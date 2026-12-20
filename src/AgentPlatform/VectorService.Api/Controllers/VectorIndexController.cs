using AgentPlatform.VectorService.Api.Adapters;
using AgentPlatform.VectorService.Api.Requests;
using BuildingBlocks.AspNetCore.Api;
using BuildingBlocks.AspNetCore.Controllers;
using Microsoft.AspNetCore.Mvc;
using VectorService.Contracts.Requests;

namespace AgentPlatform.VectorService.Api.Controllers;

/// <summary>内部向量联调接口，生产接入前仍需服务身份和工作空间授权。</summary>
[Route("internal/vector/v1/indexes")]
public sealed class VectorIndexController : ApiControllerBase
{
    /// <summary>当前部署的向量存储适配器。</summary>
    private readonly IVectorStoreAdapter _store;

    /// <summary>绑定联调存储。</summary>
    /// <param name="store">内部向量存储。</param>
    public VectorIndexController(IVectorStoreAdapter store) => _store = store;

    /// <summary>按逻辑编码创建索引，同编码沿用原配置。</summary>
    /// <param name="request">向量服务请求。</param>
    /// <param name="cancellationToken">请求取消信号。</param>
    /// <returns>向量操作响应。</returns>
    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromBody] CreateVectorIndexRequest request,
        CancellationToken cancellationToken)
    {
        var response = await _store.CreateIndexAsync(request, cancellationToken);
        return Ok(Success(response));
    }

    /// <summary>按编码查找索引，未找到时返回 404。</summary>
    /// <param name="indexCode">索引编码。</param>
    /// <param name="cancellationToken">请求取消信号。</param>
    /// <returns>向量操作响应。</returns>
    [HttpGet("{indexCode}")]
    public async Task<IActionResult> GetAsync([FromRoute] string indexCode,
        CancellationToken cancellationToken)
    {
        var response = await _store.GetIndexAsync(new GetVectorIndexRequest { IndexCode = indexCode }, cancellationToken);
        return response is null
            ? NotFound(new ApiResponse<ErrorData> { Code = 40401, Message = "vector index not found", RequestId = RequestId })
            : Ok(Success(response));
    }

    /// <summary>批量写入向量，维度不符时中止后续写入。</summary>
    /// <param name="indexCode">索引编码。</param>
    /// <param name="request">向量服务请求。</param>
    /// <param name="cancellationToken">请求取消信号。</param>
    /// <returns>向量操作响应。</returns>
    [HttpPost("{indexCode}/vectors:upsert")]
    public async Task<IActionResult> UpsertAsync([FromRoute] string indexCode, [FromBody] VectorUpsertRequest request,
        CancellationToken cancellationToken)
    {
        await _store.UpsertAsync(new UpsertVectorsRequest { IndexCode = indexCode, Request = request }, cancellationToken);
        return Ok(Success(new { count = request.Items.Count }));
    }

    /// <summary>按元数据和相似度查询分段。</summary>
    /// <param name="indexCode">索引编码。</param>
    /// <param name="request">向量服务请求。</param>
    /// <param name="cancellationToken">请求取消信号。</param>
    /// <returns>向量操作响应。</returns>
    [HttpPost("{indexCode}/vectors:query")]
    public async Task<IActionResult> QueryAsync([FromRoute] string indexCode, [FromBody] VectorQueryRequest request,
        CancellationToken cancellationToken)
    {
        var hits = await _store.QueryAsync(new SearchVectorsRequest { IndexCode = indexCode, Request = request }, cancellationToken);
        return Ok(Success(hits));
    }

    /// <summary>批量删除向量并返回实际删除数。</summary>
    /// <param name="indexCode">索引编码。</param>
    /// <param name="request">向量服务请求。</param>
    /// <param name="cancellationToken">请求取消信号。</param>
    /// <returns>向量操作响应。</returns>
    [HttpPost("{indexCode}/vectors:delete")]
    public async Task<IActionResult> DeleteAsync([FromRoute] string indexCode, [FromBody] DeleteVectorsRequest request,
        CancellationToken cancellationToken)
    {
        var count = await _store.DeleteAsync(new RemoveVectorsRequest { IndexCode = indexCode, VectorIds = request.VectorIds }, cancellationToken);
        return Ok(Success(new { count }));
    }
}
