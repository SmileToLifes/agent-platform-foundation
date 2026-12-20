namespace Dictionaries.Domain.Criteria;

/// <summary>按工作空间限定查询。</summary>
public sealed class DictionaryCriteria
{
    /// <summary>已授权工作空间。</summary>
    public required Guid WorkspaceId { get; init; }

    /// <summary>字典或字典项编码。</summary>
    public string? Code { get; init; }

    /// <summary>父级标识。</summary>
    public Guid? DictionaryId { get; init; }
}
