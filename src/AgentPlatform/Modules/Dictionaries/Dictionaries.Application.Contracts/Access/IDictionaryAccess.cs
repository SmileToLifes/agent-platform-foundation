using Dictionaries.Application.Contracts.Scopes;

namespace Dictionaries.Application.Contracts.Access;

/// <summary>从宿主身份获取字典读取和维护权限。</summary>
public interface IDictionaryAccess
{
    /// <summary>无权读取时返回空。</summary>
    DictionaryScope? Current { get; }
}
