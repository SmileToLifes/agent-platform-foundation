using System.Collections.Immutable;

namespace Tools.Application.Contracts;

/// <summary>由宿主提供的执行身份，不能从模型输出构造。</summary>
public sealed record ExecutionScope
{
    /// <summary>当前工作空间。</summary>
    public required Guid WorkspaceId { get; init; }

    /// <summary>已认证主体。</summary>
    public required Guid ActorId { get; init; }

    /// <summary>不可变智能体版本。</summary>
    public required Guid VersionId { get; init; }

    /// <summary>本轮执行的审计关联标识。</summary>
    public required Guid ExecutionId { get; init; }
}
