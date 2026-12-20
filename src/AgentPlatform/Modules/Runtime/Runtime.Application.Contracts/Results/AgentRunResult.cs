using Runtime.Application.Contracts.Dtos;

namespace Runtime.Application.Contracts.Results;

/// <summary>一次成功执行的回答与轨迹。</summary>
public sealed class AgentRunResult
{
    /// <summary>最终文本。</summary>
    public required string Answer { get; init; }

    /// <summary>已完成的工具调用。</summary>
    public required IReadOnlyList<ToolTraceDto> Calls { get; init; }
}
