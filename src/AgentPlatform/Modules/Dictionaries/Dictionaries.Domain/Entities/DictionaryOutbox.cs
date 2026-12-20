namespace Dictionaries.Domain.Entities;

/// <summary>待投递的字典变更事件。</summary>
public sealed record DictionaryOutbox
{
    /// <summary>事件标识。</summary>
    public required Guid Id { get; init; }

    /// <summary>所属工作空间。</summary>
    public required Guid WorkspaceId { get; init; }

    /// <summary>操作人。</summary>
    public required Guid ActorId { get; init; }

    /// <summary>变更时间。</summary>
    public required DateTimeOffset CreatedAt { get; init; }

    /// <summary>包含变更前后值的审计事件。</summary>
    public required string Payload { get; init; }

    /// <summary>成功投递时间。</summary>
    public DateTimeOffset? PublishedAt { get; init; }
}
