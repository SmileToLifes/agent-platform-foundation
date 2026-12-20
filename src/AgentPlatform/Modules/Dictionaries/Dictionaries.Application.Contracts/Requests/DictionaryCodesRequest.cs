namespace Dictionaries.Application.Contracts.Requests;

/// <summary>批量解析同一字典内的项。</summary>
public sealed class DictionaryCodesRequest
{
    /// <summary>字典编码。</summary>
    public required string DictionaryCode { get; init; }

    /// <summary>需要检验的项编码。</summary>
    public required IReadOnlyList<string> Codes { get; init; }
}
