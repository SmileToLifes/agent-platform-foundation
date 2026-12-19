namespace Agents.Domain.Repositories;

/// <summary>智能体归属范围。</summary>
public sealed class OwnedAgentCriteria
{
    /// <summary>资源所属工作空间标识。</summary>
    public required Guid WorkspaceId { get; init; }

    /// <summary>智能体所有者的用户标识。</summary>
    public required Guid OwnerId { get; init; }
}
