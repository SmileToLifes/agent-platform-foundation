using ModelGateway.Application.Contracts.Dtos;

namespace ModelGateway.Application.Contracts.Contexts;

/// <summary>一次实际网关调用的归属信息。</summary>
public sealed record ModelInvocationContext
{
    /// <summary>工作空间。</summary>
    public required Guid WorkspaceId { get; init; }

    /// <summary>智能体执行标识。</summary>
    public required Guid ExecutionId { get; init; }

    /// <summary>智能体发布版本。</summary>
    public required Guid VersionId { get; init; }

    /// <summary>本次请求标识，重投同一用量事件时保持不变。</summary>
    public required Guid CallId { get; init; }

    /// <summary>模型节点快照。</summary>
    public required ModelNodeDto Node { get; init; }

    /// <summary>在模型请求发出前检查归属，避免产生无法分摊的费用。</summary>
    public void Validate()
    {
        if (Node is null || WorkspaceId == Guid.Empty || ExecutionId == Guid.Empty || VersionId == Guid.Empty ||
            CallId == Guid.Empty || Node.AgentId == Guid.Empty || Node.ModelId == Guid.Empty || Node.ModelRevisionId == Guid.Empty ||
            new[] { Node.NodeId, Node.NodeName, Node.ModelName, Node.AgentName }.Any(s => string.IsNullOrWhiteSpace(s) || s.Length > 256))
            throw new ArgumentException("模型调用归属缺失或名称超过 256 个字符。");
    }
}
