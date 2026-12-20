using Dictionaries.Domain.Criteria;

namespace Dictionaries.Domain.IServices;

/// <summary>定义字典编码与可编辑字段的业务约束。</summary>
public interface IDictionaryDomainService
{
    /// <summary>校验定义和选项的编码、名称、描述及排序。</summary>
    /// <param name="criteria">待校验字段。</param>
    /// <returns>所有字段均合法时为真。</returns>
    bool IsValid(DictionaryEntryCriteria criteria);

    /// <summary>校验字典标识。</summary>
    /// <param name="criteria">含字典编码的查找条件。</param>
    /// <returns>编码符合规范时为真。</returns>
    bool HasValidCode(DictionaryCodeCriteria criteria);
}
