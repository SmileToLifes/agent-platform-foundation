namespace ModelGateway.Application.Contracts.Results;

/// <summary>一次决策只能返回文本或一次无参调用请求。</summary>
public sealed class ModelDecisionResult
{
    /// <summary>最终回答。</summary>
    public string? Text { get; init; }

    /// <summary>工具别名，无调用时为空。</summary>
    public string? Name { get; init; }

    /// <summary>本轮调用标识。</summary>
    public string? CallId { get; init; }
}
