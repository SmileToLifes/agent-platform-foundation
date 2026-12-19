namespace Dictionaries.Application.Contracts;

/// <summary>字典操作结果。</summary>
public sealed class DictionaryResult
{
    /// <summary>稳定错误码，空表示成功。</summary>
    public string? Error { get; init; }

    /// <summary>按排序和编码排列的记录。</summary>
    public required IReadOnlyList<DictionaryItemDto> Items { get; init; }
}
