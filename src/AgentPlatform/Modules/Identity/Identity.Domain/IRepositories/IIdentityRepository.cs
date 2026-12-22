using Identity.Domain.Entities;
using Identity.Domain.Criteria;
using Identity.Domain.Changes;

namespace Identity.Domain.IRepositories;

/// <summary>身份绑定及个人空间存储。</summary>
public interface IIdentityRepository
{
    /// <summary>查询已绑定的外部身份。</summary>
    /// <param name="request">查询或变更条件。</param>
    /// <param name="cancellationToken">取消信号。</param>
    /// <returns>匹配结果或提交是否成功。</returns>
    Task<UserIdentity?> FindAsync(IdentityCriteria request, CancellationToken cancellationToken);

    /// <summary>查询可登录账号的个人空间。</summary>
    /// <param name="request">查询或变更条件。</param>
    /// <param name="cancellationToken">取消信号。</param>
    /// <returns>匹配结果或提交是否成功。</returns>
    Task<PersonalWorkspace?> ActiveAsync(AccountCriteria request, CancellationToken cancellationToken);

    /// <summary>提交一批绑定与审计变更。</summary>
    /// <param name="request">查询或变更条件。</param>
    /// <param name="cancellationToken">取消信号。</param>
    /// <returns>匹配结果或提交是否成功。</returns>
    Task<bool> CommitAsync(IdentityChange request, CancellationToken cancellationToken);
}
