using Dictionaries.Domain.Criteria;
using Dictionaries.Domain.IServices;
using System.Text.RegularExpressions;

namespace Dictionaries.Domain.Services;

/// <summary>统一校验字典定义和选项，不依赖宿主身份或数据库。</summary>
public sealed class DictionaryDomainService : IDictionaryDomainService
{
    /// <summary>稳定编码以小写字母开头，最多六十四个字符。</summary>
    private static readonly Regex CodePattern = new(@"\A[a-z][a-z0-9_]{0,63}\z", RegexOptions.CultureInvariant);

    /// <inheritdoc />
    public bool HasValidCode(DictionaryCodeCriteria criteria) => CodePattern.IsMatch(criteria.Code ?? "");

    /// <inheritdoc />
    public bool IsValid(DictionaryEntryCriteria criteria) =>
        HasValidCode(new DictionaryCodeCriteria { Code = criteria.DictionaryCode }) &&
        !string.IsNullOrWhiteSpace(criteria.Name) && criteria.Name.Length <= 128 &&
        criteria.Description?.Length is null or <= 512 &&
        (criteria.ItemCode is null
            ? criteria.SortOrder == 0
            : criteria.SortOrder >= 0 && CodePattern.IsMatch(criteria.ItemCode));
}
