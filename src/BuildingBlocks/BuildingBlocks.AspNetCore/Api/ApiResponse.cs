namespace BuildingBlocks.AspNetCore.Api;

/// <summary>统一 HTTP 业务响应，使用请求标识关联日志。</summary>
/// <typeparam name="T">成功响应的业务数据类型。</typeparam>
/// <param name="Code">业务结果码，零表示成功。</param>
/// <param name="Message">可向调用方展示的提示信息。</param>
/// <param name="Data">成功时返回的业务负载，失败时为类型默认值。</param>
/// <param name="RequestId">关联本次 HTTP 请求及日志的标识。</param>
public sealed record ApiResponse<T>(int Code, string Message, T? Data, string RequestId)
{
    /// <summary>使用业务码 0 封装成功结果。</summary>
    /// <param name="data">本次调用返回的业务数据。</param>
    /// <param name="requestId">关联请求和日志的跟踪标识。</param>
    /// <returns>包含业务数据和请求标识的响应。</returns>
    public static ApiResponse<T> Success(T data, string requestId) =>
        new(0, "success", data, requestId);

    /// <summary>封装业务错误并清空数据字段。</summary>
    /// <param name="code">稳定的业务错误码。</param>
    /// <param name="message">可向调用方展示的错误提示。</param>
    /// <param name="requestId">关联请求和日志的跟踪标识。</param>
    /// <returns>包含错误码、提示信息和请求标识的响应。</returns>
    public static ApiResponse<T> Failure(int code, string message, string requestId) =>
        new(code, message, default, requestId);
}

/// <summary>面向调用方的错误信息，不包含堆栈或内部凭据。</summary>
/// <param name="Code">客户端可识别的错误编码。</param>
/// <param name="Message">可向调用方展示的提示信息。</param>
public sealed record ErrorData(string Code, string Message);
