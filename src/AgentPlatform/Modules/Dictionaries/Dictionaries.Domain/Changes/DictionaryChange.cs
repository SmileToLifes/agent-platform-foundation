using Dictionaries.Domain.Entities;

namespace Dictionaries.Domain.Changes;

/// <summary>单次原子变更。</summary>
public sealed class DictionaryChange
{
    /// <summary>待保存的定义。</summary>
    public DictionaryDefinition? Definition { get; init; }

    /// <summary>待保存的字典项。</summary>
    public DictionaryItem? Item { get; init; }

    /// <summary>本次变更审计事件。</summary>
    public required DictionaryOutbox Event { get; init; }
}
