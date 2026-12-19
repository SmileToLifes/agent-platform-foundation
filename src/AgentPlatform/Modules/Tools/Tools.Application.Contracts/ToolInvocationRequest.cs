using System.Collections.Immutable;

namespace Tools.Application.Contracts;

/// <summary>工具调用参数。</summary>
public sealed class ToolInvocationRequest
{
    /// <summary>模型选择的候选别名。</summary>
    public required string Name { get; init; }
}
