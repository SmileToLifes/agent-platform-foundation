using Identity.Application.Contracts.IServices;
using Identity.Application.Contracts.Sessions;
using Identity.Application.Contracts.Requests;
using Identity.Domain.IRepositories;
using Identity.Domain.Entities;
using Identity.Domain.Changes;
using Identity.Domain.Criteria;
using Microsoft.AspNetCore.Identity;

namespace Identity.Application.Services;

/// <summary>按身份源和稳定标识登录，不按姓名或邮箱合并账号。</summary>
internal sealed class IdentityAppService : IIdentityAppService
{
    /// <summary>身份事务存储。</summary>
    private readonly IIdentityRepository _store;

    /// <summary>框架密码哈希器。</summary>
    private readonly IPasswordHasher<string> _hasher;

    /// <summary>装配身份登录依赖。</summary>
    /// <param name="store">账号与空间存储。</param>
    /// <param name="hasher">密码保护组件。</param>
    public IdentityAppService(IIdentityRepository store, IPasswordHasher<string> hasher)
    {
        _store = store;
        _hasher = hasher;
    }

    /// <summary>复核账号是否启用且仍拥有会话中的个人空间。</summary>
    /// <param name="session">从受保护凭据恢复的会话。</param>
    /// <param name="cancellationToken">请求取消信号。</param>
    /// <returns>账号有效且归属一致时返回真。</returns>
    public async Task<bool> IsActiveAsync(PersonalSession session, CancellationToken cancellationToken) =>
        (await _store.ActiveAsync(new AccountCriteria { UserId = session.UserId }, cancellationToken))?.Id == session.WorkspaceId;

    /// <summary>核验本地凭据或已验证的外部身份，首次登录时创建个人空间。</summary>
    /// <param name="request">登录或主动绑定请求。</param>
    /// <param name="cancellationToken">请求取消信号。</param>
    /// <returns>认证成功后的个人会话，验证失败或绑定冲突时为空。</returns>
    public async Task<PersonalSession?> AuthenticateAsync(SignInRequest request, CancellationToken cancellationToken)
    {
        var local = request.ProviderCode == "local";
        var subject = local ? request.ExternalId.Trim().ToUpperInvariant() : request.ExternalId;
        if (string.IsNullOrWhiteSpace(subject) || subject.Length > 256 || subject.Any(char.IsControl) ||
            string.IsNullOrWhiteSpace(request.ProviderCode) || request.ProviderCode.Length > 256 ||
            (local && (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length is < 12 or > 256 ||
                       request.LinkUserId.HasValue))) return null;

        var criteria = new IdentityCriteria { ProviderCode = request.ProviderCode, ExternalId = subject };
        var identity = await _store.FindAsync(criteria, cancellationToken);
        if (local)
        {
            if (request.IsRegistration && identity != null) return null;
            if (!request.IsRegistration)
            {
                if (identity?.PasswordHash is not string hash)
                {
                    _hasher.HashPassword(subject, request.Password!);
                    return null;
                }
                if (_hasher.VerifyHashedPassword(subject, hash, request.Password!) == PasswordVerificationResult.Failed)
                    return null;
            }
        }

        // 绑定只能增加已验证的新登录方式，不能迁移其他账号的身份。
        if (request.LinkUserId.HasValue && identity != null && identity.UserId != request.LinkUserId) return null;
        var existing = request.LinkUserId ?? identity?.UserId;
        var user = existing ?? Guid.CreateVersion7();
        var space = existing.HasValue
            ? await _store.ActiveAsync(new AccountCriteria { UserId = user }, cancellationToken)
            : new PersonalWorkspace { Id = Guid.CreateVersion7(), OwnerId = user };
        if (space == null) return null;

        var change = new IdentityChange
        {
            Account = existing.HasValue ? null : new UserAccount { Id = user, IsEnabled = true },
            Workspace = existing.HasValue ? null : space,
            Binding = identity != null ? null : new UserIdentity
            {
                Id = Guid.CreateVersion7(), UserId = user, ProviderCode = criteria.ProviderCode,
                ExternalId = subject, PasswordHash = local ? _hasher.HashPassword(subject, request.Password!) : null
            },
            Audit = new IdentityEvent
            {
                Id = Guid.CreateVersion7(), WorkspaceId = space.Id, UserId = user, CreatedAt = DateTimeOffset.UtcNow,
                Action = request.LinkUserId.HasValue ? "link" : existing.HasValue ? "login" : "create"
            }
        };
        return await _store.CommitAsync(change, cancellationToken)
            ? new PersonalSession { UserId = user, WorkspaceId = space.Id } : null;
    }
}
