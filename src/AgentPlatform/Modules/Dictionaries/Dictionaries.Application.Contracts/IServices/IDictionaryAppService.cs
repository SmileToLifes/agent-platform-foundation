using Dictionaries.Application.Contracts.Requests;
using Dictionaries.Application.Contracts.Results;

namespace Dictionaries.Application.Contracts.IServices;

/// <summary>字典管理和历史解析应用契约。</summary>
public interface IDictionaryAppService
{
    /// <summary>查询定义或选项。</summary>
    /// <param name="request">本次操作的参数。</param>
    /// <param name="cancellationToken">取消信号。</param>
    /// <returns>记录或错误码。</returns>
    Task<DictionaryResult> ListAsync(DictionaryQueryRequest request, CancellationToken cancellationToken);

    /// <summary>创建或修改记录。</summary>
    /// <param name="request">本次操作的参数。</param>
    /// <param name="cancellationToken">取消信号。</param>
    /// <returns>记录或错误码。</returns>
    Task<DictionaryResult> SaveAsync(SaveDictionaryRequest request, CancellationToken cancellationToken);

    /// <summary>校验全部编码可选。</summary>
    /// <param name="request">本次操作的参数。</param>
    /// <param name="cancellationToken">取消信号。</param>
    /// <returns>记录或错误码。</returns>
    Task<DictionaryResult> ValidateAsync(DictionaryCodesRequest request, CancellationToken cancellationToken);

    /// <summary>解析历史编码并保留停用状态。</summary>
    /// <param name="request">本次操作的参数。</param>
    /// <param name="cancellationToken">取消信号。</param>
    /// <returns>记录或错误码。</returns>
    Task<DictionaryResult> ResolveAsync(DictionaryCodesRequest request, CancellationToken cancellationToken);
}
