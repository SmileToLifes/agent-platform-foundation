using Tools.Application.Contracts.Definitions;
using Tools.Application.Contracts.Scopes;

namespace Tools.Mcp.Options;

/// <summary>授权工具绑定配置。</summary>
public sealed class McpBindingOptions
{
    /// <summary>工具修订。</summary>
    public required ToolDefinition Definition { get; init; }

    /// <summary>执行范围。</summary>
    public required ExecutionScope Scope { get; init; }

    /// <summary>远程名称。</summary>
    public required string RemoteName { get; init; }

    /// <summary>已审核的结构。</summary>
    public required string ApprovedSchema { get; init; }
}
