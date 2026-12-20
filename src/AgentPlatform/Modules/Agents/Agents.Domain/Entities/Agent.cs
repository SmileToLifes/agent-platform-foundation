namespace Agents.Domain.Entities;

/// <summary>智能体主记录，保存工作空间归属、所有者和生命周期状态，版本内容单独管理。</summary>
public sealed class Agent
{
    /// <summary>供 EF Core 从持久化记录还原实体，禁止外部直接构造未初始化的聚合。</summary>
    private Agent() { }

    /// <summary>智能体唯一标识。</summary>
    public Guid Id { get; private set; }

    /// <summary>资源所属工作空间标识。</summary>
    public Guid WorkspaceId { get; private set; }

    /// <summary>智能体所有者的用户标识。</summary>
    public Guid? OwnerId { get; private set; }

    /// <summary>工作空间内未删除智能体的唯一编码。</summary>
    public string Code { get; private set; } = null!;

    /// <summary>智能体显示名称。</summary>
    public string Name { get; private set; } = null!;

    /// <summary>可选的智能体用途说明。</summary>
    public string? Description { get; private set; }

    /// <summary>智能体当前业务状态。</summary>
    public string Status { get; private set; } = null!;

    /// <summary>更新时用于检测并发冲突的行版本。</summary>
    public long RowVersion { get; private set; }

    /// <summary>记录创建时间（UTC）。</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>最近一次更新时间（UTC）。</summary>
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>软删除时间（UTC），为空表示仍可参与查询。</summary>
    public DateTimeOffset? DeletedAt { get; private set; }
}
