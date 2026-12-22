using Identity.Domain.Entities;

namespace Identity.Domain.Changes;

/// <summary>原子保存身份及事件。</summary>
public sealed class IdentityChange
{
    /// <summary>新建账号。</summary>
    public UserAccount? Account { get; init; }
    /// <summary>新建空间。</summary>
    public PersonalWorkspace? Workspace { get; init; }
    /// <summary>新增登录方式。</summary>
    public UserIdentity? Binding { get; init; }
    /// <summary>审计事件。</summary>
    public required IdentityEvent Audit { get; init; }
}

