namespace Identity.Domain.Entities;

/// <summary>已验证的登录身份。</summary>
public sealed class UserIdentity
{
    /// <summary>绑定标识。</summary>
    public required Guid Id { get; init; }
    /// <summary>平台用户。</summary>
    public required Guid UserId { get; init; }
    /// <summary>身份源实例。</summary>
    public required string ProviderCode { get; init; }
    /// <summary>稳定外部标识。</summary>
    public required string ExternalId { get; init; }
    /// <summary>仅本地账号有密码摘要。</summary>
    public string? PasswordHash { get; init; }
}
