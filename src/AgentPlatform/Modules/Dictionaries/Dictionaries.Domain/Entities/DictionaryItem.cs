namespace Dictionaries.Domain.Entities;

/// <summary>字典项。</summary>
public sealed record DictionaryItem
{
    /// <summary>主键。</summary>
    public required Guid Id { get; init; }

    /// <summary>工作空间。</summary>
    public required Guid WorkspaceId { get; init; }

    /// <summary>不可修改的稳定编码。</summary>
    public required string Code { get; init; }

    /// <summary>显示名称。</summary>
    public required string Name { get; init; }

    /// <summary>业务含义。</summary>
    public string? Description { get; init; }

    /// <summary>启用标志。</summary>
    public required bool IsEnabled { get; init; }

    /// <summary>乐观锁版本。</summary>
    public required long RowVersion { get; init; }

    /// <summary>创建时间。</summary>
    public required DateTimeOffset CreatedAt { get; init; }

    /// <summary>创建人。</summary>
    public required Guid CreatedBy { get; init; }

    /// <summary>更新时间。</summary>
    public required DateTimeOffset UpdatedAt { get; init; }

    /// <summary>更新人。</summary>
    public required Guid UpdatedBy { get; init; }

    /// <summary>所属字典。</summary>
    public required Guid DictionaryId { get; init; }

    /// <summary>显示顺序。</summary>
    public required int SortOrder { get; init; }
}
