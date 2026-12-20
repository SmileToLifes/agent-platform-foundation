using Tools.Application.Contracts.Definitions;
using Tools.Application.Contracts.Scopes;

namespace Tools.Application.Contracts.Requests;

/// <summary>工具授权检查条件。</summary>
public sealed class ToolAccessRequest
{
    /// <summary>执行身份。</summary>
    public required ExecutionScope Scope { get; init; }

    /// <summary>待授权的精确工具修订。</summary>
    public required ToolDefinition Tool { get; init; }
}
