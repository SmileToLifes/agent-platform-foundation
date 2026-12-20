using System.Collections.Immutable;

namespace Tools.Application.Contracts.Definitions;

/// <summary>平台审核后登记的工具修订。名称同时用作模型调用别名。</summary>
public sealed record ToolDefinition
{
    /// <summary>所属工作空间。</summary>
    public required Guid WorkspaceId { get; init; }

    /// <summary>工作空间内唯一的安全调用名。</summary>
    public required string Name { get; init; }

    /// <summary>锁定服务、远端名称、输入结构及说明的修订号。</summary>
    public required string Revision { get; init; }

    /// <summary>工作空间内 tool_category 的稳定项编码。</summary>
    public required string Category { get; init; }

    /// <summary>经审核的用途说明。</summary>
    public required string Description { get; init; }

    /// <summary>用于匹配智能体描述和用户问题的词条。</summary>
    public required ImmutableArray<string> Keywords { get; init; }

    /// <summary>仅已审核、启用且只读的工具可为真。</summary>
    public bool ApprovedReadOnly { get; init; } = false;
}
