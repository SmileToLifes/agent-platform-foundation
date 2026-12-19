namespace BuildingBlocks.AspNetCore.Api;

/// <summary>面向调用方的错误信息，不包含堆栈或内部凭据。</summary>
public sealed class ErrorData
{
    /// <summary>客户端可识别的错误编码。</summary>
    public required string Code { get; init; }

    /// <summary>可向调用方展示的提示信息。</summary>
    public required string Message { get; init; }
}
