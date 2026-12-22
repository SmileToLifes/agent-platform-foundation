using Identity.Domain.Entities;
using Identity.Domain.Criteria;
using Identity.Domain.Changes;
using Identity.Domain.IRepositories;
using Microsoft.EntityFrameworkCore;

namespace Identity.EntityFrameworkCore.Repositories;

/// <summary>身份模块仓储，按应用层提交边界原子写入。</summary>
internal sealed class IdentityRepository : IIdentityRepository
{
    /// <summary>当前请求的身份上下文。</summary>
    private readonly IdentityDbContext _db;

    /// <summary>绑定身份存储。</summary>
    /// <param name="db">数据库上下文。</param>
    public IdentityRepository(IdentityDbContext db) => _db = db;

    /// <summary>按身份源和外部标识查找账号绑定。</summary>
    /// <param name="request">身份源实例及稳定的外部标识。</param>
    /// <param name="cancellationToken">请求取消信号。</param>
    /// <returns>已有的身份绑定，未找到时为空。</returns>
    public Task<UserIdentity?> FindAsync(IdentityCriteria request, CancellationToken cancellationToken) =>
        _db.Set<UserIdentity>().AsNoTracking().SingleOrDefaultAsync(x =>
            x.ProviderCode == request.ProviderCode && x.ExternalId == request.ExternalId, cancellationToken);

    /// <summary>查询启用账号拥有的个人空间。</summary>
    /// <param name="request">平台账号标识。</param>
    /// <param name="cancellationToken">请求取消信号。</param>
    /// <returns>可用的个人空间，账号停用或空间不存在时为空。</returns>
    public Task<PersonalWorkspace?> ActiveAsync(AccountCriteria request, CancellationToken cancellationToken) =>
        _db.Set<PersonalWorkspace>().AsNoTracking().Where(x => x.OwnerId == request.UserId &&
            _db.Set<UserAccount>().Any(a => a.Id == x.OwnerId && a.IsEnabled)).SingleOrDefaultAsync(cancellationToken);

    /// <summary>原子写入账号、空间、身份绑定及审计事件。</summary>
    /// <param name="request">本次认证产生的变更。</param>
    /// <param name="cancellationToken">请求取消信号。</param>
    /// <returns>提交成功时返回真，身份绑定发生唯一性冲突时返回假。</returns>
    public async Task<bool> CommitAsync(IdentityChange request, CancellationToken cancellationToken)
    {
        if (request.Account != null) _db.Add(request.Account);
        if (request.Workspace != null) _db.Add(request.Workspace);
        if (request.Binding != null) _db.Add(request.Binding);
        _db.Add(request.Audit);
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException) when (request.Binding != null)
        {
            _db.ChangeTracker.Clear();
            var binding = request.Binding;
            if (await _db.Set<UserIdentity>().AnyAsync(x => x.ProviderCode == binding.ProviderCode &&
                (x.ExternalId == binding.ExternalId || x.UserId == binding.UserId), cancellationToken)) return false;
            throw;
        }
    }
}
