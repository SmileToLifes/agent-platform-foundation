namespace Tools.Application.Contracts.Requests;

/// <summary>工具调用参数。</summary>
public sealed class ToolInvocationRequest
{
    /// <summary>模型选择的候选别名。</summary>
    public required string Name { get; init; }
}
