using Dictionaries.Application.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Dictionaries.HttpApi;

/// <summary>工作空间字典管理端点。</summary>
public static class DictionaryEndpoints
{
    /// <summary>映射字典及选项的管理和读取端点。</summary>
    /// <param name="routes">版本化接口路由。</param>
    public static void MapDictionaryEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/dictionaries");
        // 选项和管理内容随工作空间与权限变化，禁止共享缓存。
        group.AddEndpointFilter(async (context, next) =>
        {
            context.HttpContext.Response.Headers.CacheControl = "no-store";
            return await next(context);
        });
        // 列出当前工作空间的字典。
        group.MapGet("/", async (bool? includeDisabled, IDictionaryAppService service, CancellationToken cancellationToken) =>
            Respond(await service.ListAsync(new DictionaryQueryRequest
            {
                IncludeDisabled = includeDisabled == true
            }, cancellationToken)));
        // 默认只返回可选项，历史回显可显式包含已停用项。
        group.MapGet("/{code}/items", async (string code, bool? includeDisabled, IDictionaryAppService service,
            CancellationToken cancellationToken) => Respond(await service.ListAsync(new DictionaryQueryRequest
            {
                DictionaryCode = code,
                IncludeDisabled = includeDisabled == true
            }, cancellationToken)));
        // 稳定编码位于路径中，禁止通过请求体覆盖。
        group.MapPut("/{code}", async (string code, DictionaryEntryDto body, IDictionaryAppService service,
            CancellationToken cancellationToken) => Respond(await service.SaveAsync(new SaveDictionaryRequest
            {
                DictionaryCode = code,
                Entry = body
            }, cancellationToken)));
        // 创建、改名、调整排序及启停字典项。
        group.MapPut("/{code}/items/{item}", async (string code, string item, DictionaryEntryDto body,
            IDictionaryAppService service, CancellationToken cancellationToken) =>
            Respond(await service.SaveAsync(new SaveDictionaryRequest
            {
                DictionaryCode = code,
                ItemCode = item,
                Entry = body
            }, cancellationToken)));
        // 批量校验选项，任意一项失效时拒绝整批。
        group.MapPost("/validate", async (DictionaryCodesRequest body, IDictionaryAppService service,
            CancellationToken cancellationToken) => Respond(await service.ValidateAsync(body, cancellationToken)));
        // 批量回显含停用项的历史值。
        group.MapPost("/resolve", async (DictionaryCodesRequest body, IDictionaryAppService service,
            CancellationToken cancellationToken) => Respond(await service.ResolveAsync(body, cancellationToken)));
    }

    /// <summary>保留稳定业务错误码并映射 HTTP 状态。</summary>
    /// <param name="result">应用服务结果。</param>
    /// <returns>可序列化的字典结果。</returns>
    private static IResult Respond(DictionaryResult result) => Results.Json(result, statusCode: result.Error switch
    {
        null => 200,
        "forbidden" => 403,
        "not_found" => 404,
        "version_conflict" => 409,
        _ => 400
    });
}
