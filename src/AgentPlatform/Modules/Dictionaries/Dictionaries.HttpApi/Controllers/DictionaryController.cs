using BuildingBlocks.AspNetCore.Controllers;
using Dictionaries.Application.Contracts.Dtos;
using Dictionaries.Application.Contracts.IServices;
using Dictionaries.Application.Contracts.Requests;
using Dictionaries.Application.Contracts.Results;
using Microsoft.AspNetCore.Mvc;

namespace Dictionaries.HttpApi.Controllers;

/// <summary>工作空间字典管理，读取和维护权限由应用服务校验。</summary>
[Route("api/v1/dictionaries")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class DictionaryController : ApiControllerBase
{
    /// <summary>字典应用服务。</summary>
    private readonly IDictionaryAppService _service;

    /// <summary>绑定当前工作空间的字典服务。</summary>
    /// <param name="service">字典应用服务。</param>
    public DictionaryController(IDictionaryAppService service) => _service = service;

    /// <summary>读取当前工作空间的字典定义。</summary>
    /// <param name="includeDisabled">是否列出停用定义。</param>
    /// <param name="cancellationToken">取消信号。</param>
    /// <returns>定义列表或权限错误。</returns>
    [HttpGet]
    public async Task<IActionResult> ListAsync([FromQuery] bool? includeDisabled, CancellationToken cancellationToken) =>
        Respond(await _service.ListAsync(new DictionaryQueryRequest
        {
            IncludeDisabled = includeDisabled == true
        }, cancellationToken));

    /// <summary>按排序和编码读取字典项，未找到父级时返回 404。</summary>
    /// <param name="code">字典编码。</param>
    /// <param name="includeDisabled">是否包含停用项。</param>
    /// <param name="cancellationToken">取消信号。</param>
    /// <returns>可见字典项。</returns>
    [HttpGet("{code}/items")]
    public async Task<IActionResult> ListItemsAsync([FromRoute] string code, [FromQuery] bool? includeDisabled,
        CancellationToken cancellationToken) =>
        Respond(await _service.ListAsync(new DictionaryQueryRequest
        {
            DictionaryCode = code, IncludeDisabled = includeDisabled == true
        }, cancellationToken));

    /// <summary>创建或更新字典，重复创建或版本冲突返回 409。</summary>
    /// <param name="code">路径中的稳定字典编码。</param>
    /// <param name="body">完整可编辑字段。</param>
    /// <param name="cancellationToken">取消信号。</param>
    /// <returns>更新后的定义或错误。</returns>
    [HttpPut("{code}")]
    public async Task<IActionResult> SaveAsync([FromRoute] string code, [FromBody] DictionaryEntryDto body,
        CancellationToken cancellationToken) =>
        Respond(await _service.SaveAsync(new SaveDictionaryRequest
        {
            DictionaryCode = code, Entry = body
        }, cancellationToken));

    /// <summary>创建、修改或停启选项，版本冲突返回 409。</summary>
    /// <param name="code">父字典编码。</param>
    /// <param name="item">字典项编码。</param>
    /// <param name="body">完整可编辑字段。</param>
    /// <param name="cancellationToken">取消信号。</param>
    /// <returns>更新后的选项或错误。</returns>
    [HttpPut("{code}/items/{item}")]
    public async Task<IActionResult> SaveItemAsync([FromRoute] string code, [FromRoute] string item,
        [FromBody] DictionaryEntryDto body, CancellationToken cancellationToken) =>
        Respond(await _service.SaveAsync(new SaveDictionaryRequest
        {
            DictionaryCode = code, ItemCode = item, Entry = body
        }, cancellationToken));

    /// <summary>校验整批选项是否可选，存在未知或停用项时返回 400。</summary>
    /// <param name="body">字典和项编码列表。</param>
    /// <param name="cancellationToken">取消信号。</param>
    /// <returns>批量校验结果。</returns>
    [HttpPost("validate")]
    public async Task<IActionResult> ValidateAsync([FromBody] DictionaryCodesRequest body, CancellationToken cancellationToken) =>
        Respond(await _service.ValidateAsync(body, cancellationToken));

    /// <summary>解析历史选项，遇到未知编码时保留已知项并返回 400。</summary>
    /// <param name="body">待解析的字典和项编码。</param>
    /// <param name="cancellationToken">取消信号。</param>
    /// <returns>包含停用状态的解析结果。</returns>
    [HttpPost("resolve")]
    public async Task<IActionResult> ResolveAsync([FromBody] DictionaryCodesRequest body, CancellationToken cancellationToken) =>
        Respond(await _service.ResolveAsync(body, cancellationToken));

    /// <summary>保留现有字典响应结构和错误码。</summary>
    /// <param name="result">应用服务结果。</param>
    /// <returns>对应状态码的字典响应。</returns>
    private IActionResult Respond(DictionaryResult result) => StatusCode(result.Error switch
    {
        null => 200,
        "forbidden" => 403,
        "not_found" => 404,
        "version_conflict" => 409,
        _ => 400
    }, result);
}
