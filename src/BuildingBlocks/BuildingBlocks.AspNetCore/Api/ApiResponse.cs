namespace BuildingBlocks.AspNetCore.Api;

/// <summary>统一 HTTP 业务响应，使用请求标识关联日志。</summary>
/// <typeparam name="T">成功响应的业务数据类型。</typeparam>
public sealed class ApiResponse<T>
{
    /// <summary>业务结果码，零表示成功。</summary>
    public required int Code { get; init; }

    /// <summary>可向调用方展示的提示信息。</summary>
    public required string Message { get; init; }

    /// <summary>成功时返回的业务负载，失败时为类型默认值。</summary>
    public T? Data { get; init; }

    /// <summary>关联本次 HTTP 请求及日志的标识。</summary>
    public required string RequestId { get; init; }
}
