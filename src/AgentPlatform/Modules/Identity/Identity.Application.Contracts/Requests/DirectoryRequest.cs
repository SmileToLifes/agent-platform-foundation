namespace Identity.Application.Contracts.Requests;

/// <summary>目录凭据验证。</summary>
public sealed class DirectoryRequest
{
    /// <summary>目录短账号和密码。</summary>
    public required PasswordRequest Credentials { get; init; }
    /// <summary>近期登录用户。</summary>
    public Guid? LinkUserId { get; init; }
}
