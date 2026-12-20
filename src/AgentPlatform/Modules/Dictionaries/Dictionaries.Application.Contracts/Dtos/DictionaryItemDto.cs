namespace Dictionaries.Application.Contracts.Dtos;

/// <summary>带实际可用状态的字典记录。</summary>
public sealed record DictionaryItemDto
{
    /// <summary>稳定编码。</summary>
    public required string Code { get; init; }

    /// <summary>当前字段。</summary>
    public required DictionaryEntryDto Entry { get; init; }

    /// <summary>当前及父级均启用。</summary>
    public required bool IsAvailable { get; init; }
}
