namespace ModelGateway.Application.Contracts.Summaries;

/// <summary>分组后的用量，计数只累加已知值。</summary>
public sealed record TokenUsageSummary
{
    /// <summary>网关请求次数，含失败。</summary>
    public required long Calls { get; init; }

    /// <summary>失败或取消次数。</summary>
    public required long Failures { get; init; }

    /// <summary>已知输入 Token，全部未知时为空。</summary>
    public long? Input { get; init; }

    /// <summary>已知输出 Token，全部未知时为空。</summary>
    public long? Output { get; init; }

    /// <summary>已知总 Token，全部未知时为空。</summary>
    public long? Total { get; init; }

    /// <summary>总量未知的请求数。</summary>
    public required long Missing { get; init; }
}
