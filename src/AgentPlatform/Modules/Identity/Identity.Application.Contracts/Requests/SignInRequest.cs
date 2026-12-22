namespace Identity.Application.Contracts.Requests;

/// <summary>可信认证适配器构建的请求，禁止直接绑定客户端。</summary>
public sealed class SignInRequest
{
    /// <summary>已验证来源。</summary>
    public required string ProviderCode { get; init; }
    /// <summary>已验证标识或本地用户名。</summary>
    public required string ExternalId { get; init; }
    /// <summary>本地凭据。</summary>
    public string? Password { get; init; }
    /// <summary>显式创建本地账户。</summary>
    public required bool IsRegistration { get; init; }
    /// <summary>近期已认证且主动绑定的用户。</summary>
    public Guid? LinkUserId { get; init; }
}
