using Dictionaries.Application.Contracts.Dtos;

namespace Dictionaries.Application.Contracts.Requests;

/// <summary>按稳定编码维护字典或其选项。</summary>
public sealed class SaveDictionaryRequest
{
    /// <summary>字典编码。</summary>
    public required string DictionaryCode { get; init; }

    /// <summary>字典项编码，操作定义时为空。</summary>
    public string? ItemCode { get; init; }

    /// <summary>提交的内容。</summary>
    public required DictionaryEntryDto Entry { get; init; }
}
