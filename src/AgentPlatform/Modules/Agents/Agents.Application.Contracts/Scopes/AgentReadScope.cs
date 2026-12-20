namespace Agents.Application.Contracts.Scopes;

/// <summary>本人智能体的读取边界，查询必须同时匹配工作空间与所有者。</summary>
public sealed record AgentReadScope
{
    /// <summary>资源所属工作空间标识。</summary>
    public required Guid WorkspaceId { get; init; }

    /// <summary>智能体所有者的用户标识。</summary>
    public required Guid OwnerId { get; init; }
}
