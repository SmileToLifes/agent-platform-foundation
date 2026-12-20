namespace Dictionaries.Domain.Criteria;

/// <summary>字典编码校验条件。</summary>
public sealed class DictionaryCodeCriteria
{
    /// <summary>需要校验的稳定编码。</summary>
    public required string Code { get; init; }
}
