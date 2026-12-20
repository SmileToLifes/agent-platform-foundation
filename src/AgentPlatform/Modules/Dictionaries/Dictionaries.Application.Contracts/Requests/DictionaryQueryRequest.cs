namespace Dictionaries.Application.Contracts.Requests;

/// <summary>获取字典定义或指定字典的项。</summary>
public sealed class DictionaryQueryRequest
{
    /// <summary>为空时列出定义。</summary>
    public string? DictionaryCode { get; init; }

    /// <summary>是否包含停用记录。</summary>
    public required bool IncludeDisabled { get; init; }
}
