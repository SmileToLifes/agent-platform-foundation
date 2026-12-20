using Dictionaries.Domain.Changes;
using Dictionaries.Domain.Criteria;
using Dictionaries.Domain.Entities;

namespace Dictionaries.Domain.IRepositories;

/// <summary>工作空间字典仓储。</summary>
public interface IDictionaryRepository
{
    /// <summary>工作空间内查找定义。</summary>
    /// <param name="request">本次操作的参数。</param>
    /// <param name="cancellationToken">取消信号。</param>
    /// <returns>字典定义。</returns>
    Task<List<DictionaryDefinition>> DefinitionsAsync(DictionaryCriteria request, CancellationToken cancellationToken);

    /// <summary>字典内查找项。</summary>
    /// <param name="request">本次操作的参数。</param>
    /// <param name="cancellationToken">取消信号。</param>
    /// <returns>字典项。</returns>
    Task<List<DictionaryItem>> ItemsAsync(DictionaryCriteria request, CancellationToken cancellationToken);

    /// <summary>一次保存业务变更与审计。</summary>
    /// <param name="request">本次操作的参数。</param>
    /// <param name="cancellationToken">取消信号。</param>
    /// <returns>发生并发冲突时返回假。</returns>
    Task<bool> SaveAsync(DictionaryChange request, CancellationToken cancellationToken);
}
