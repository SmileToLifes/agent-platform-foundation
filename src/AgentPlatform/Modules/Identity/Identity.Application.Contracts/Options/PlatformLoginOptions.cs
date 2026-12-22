namespace Identity.Application.Contracts.Options;

/// <summary>部署时选择登录方式，空端点禁用对应适配器。</summary>
public sealed class PlatformLoginOptions
{
    /// <summary>启用本地密码登录。</summary>
    public bool EnableLocal { get; set; }
    /// <summary>允许本地自助注册。</summary>
    public bool AllowRegistration { get; set; }
    /// <summary>受信任的本站 HTTPS 根地址。</summary>
    public string? PublicOrigin { get; set; }
    /// <summary>CAS 服务根地址。</summary>
    public string? CasServer { get; set; }
    /// <summary>OIDC 签发机构。</summary>
    public string? OidcAuthority { get; set; }
    /// <summary>OIDC 客户端标识。</summary>
    public string? OidcClientId { get; set; }
    /// <summary>OIDC 凭据仅通过部署环境提供。</summary>
    public string? OidcClientSecret { get; set; }
    /// <summary>AD 域控主机名。</summary>
    public string? LdapHost { get; set; }
    /// <summary>登录名的 UPN 域。</summary>
    public string? LdapDomain { get; set; }
    /// <summary>限定查询的目录根 DN。</summary>
    public string? LdapBase { get; set; }
}
