namespace Dictionaries.Application.Contracts.Dtos;

/// <summary>字典或字典项的可编辑字段。</summary>
public sealed class DictionaryEntryDto
{
    /// <summary>显示名称。</summary>
    public required string Name { get; init; }

    /// <summary>含义。</summary>
    public string? Description { get; init; }

    /// <summary>字典项排序，定义固定为零。</summary>
    public int SortOrder { get; init; }

    /// <summary>自身启用标志。</summary>
    public bool IsEnabled { get; init; } = true;

    /// <summary>新建传零，修改传读取时的版本。</summary>
    public required long RowVersion { get; init; }
}
