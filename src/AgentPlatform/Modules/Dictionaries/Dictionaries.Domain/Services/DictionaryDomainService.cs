using Dictionaries.Domain.Criteria;
using Dictionaries.Domain.IServices;
using System.Text.RegularExpressions;

namespace Dictionaries.Domain.Services;

/// <summary>统一校验字典定义和选项，不依赖宿主身份或数据库。</summary>
public sealed class DictionaryDomainService : IDictionaryDomainService
{
    /// <summary>稳定编码以小写字母开头，最多六十四个字符。</summary>
    private static readonly Regex CodePattern = new(@"\A[a-z][a-z0-9_]{0,63}\z", RegexOptions.CultureInvariant);

    /// <summary>检查编码是否以小写字母开头并满足字符和长度限制。</summary>
    /// <param name="criteria">待检查的稳定编码。</param>
    /// <returns>符合编码规则时返回真。</returns>
    public bool HasValidCode(DictionaryCodeCriteria criteria) => CodePattern.IsMatch(criteria.Code ?? "");

    /// <summary>校验字典或选项的编码、名称、说明及排序值。</summary>
    /// <param name="criteria">待保存的字典条目。</param>
    /// <returns>所有字段均符合规则时返回真。</returns>
    public bool IsValid(DictionaryEntryCriteria criteria) =>
        HasValidCode(new DictionaryCodeCriteria { Code = criteria.DictionaryCode }) &&
        !string.IsNullOrWhiteSpace(criteria.Name) && criteria.Name.Length <= 128 &&
        criteria.Description?.Length is null or <= 512 &&
        (criteria.ItemCode is null
            ? criteria.SortOrder == 0
            : criteria.SortOrder >= 0 && CodePattern.IsMatch(criteria.ItemCode));
}
