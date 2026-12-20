namespace Dictionaries.Domain.Criteria;

/// <summary>字典定义或字典项的待校验字段。</summary>
public sealed class DictionaryEntryCriteria
{
    /// <summary>所属字典编码。</summary>
    public required string DictionaryCode { get; init; }

    /// <summary>选项编码，为空表示维护字典定义。</summary>
    public string? ItemCode { get; init; }

    /// <summary>显示名称。</summary>
    public required string Name { get; init; }

    /// <summary>业务含义。</summary>
    public string? Description { get; init; }

    /// <summary>显示顺序。</summary>
    public int SortOrder { get; init; }
}
