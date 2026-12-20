using ModelGateway.Application.Contracts.Contexts;

namespace ModelGateway.Application.Contracts.Requests;

/// <summary>用量事实写入参数。</summary>
public sealed class RecordUsageRequest
{
    /// <summary>可信调用上下文。</summary>
    public required ModelInvocationContext Call { get; init; }

    /// <summary>UTC 开始时间。</summary>
    public required DateTimeOffset Started { get; init; }

    /// <summary>是否成功完成本轮模型决策。</summary>
    public required bool Success { get; init; }

    /// <summary>供应商报告的输入 Token，未知为空。</summary>
    public long? Input { get; init; }

    /// <summary>供应商报告的输出 Token，未知为空。</summary>
    public long? Output { get; init; }

    /// <summary>供应商报告的总 Token，可能缺失。</summary>
    public long? Total { get; init; }
}
