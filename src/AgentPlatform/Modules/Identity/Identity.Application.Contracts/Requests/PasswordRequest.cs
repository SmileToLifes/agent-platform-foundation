namespace Identity.Application.Contracts.Requests;

/// <summary>密码登录输入。</summary>
public sealed class PasswordRequest
{
    /// <summary>登录名。</summary>
    public required string Username { get; init; }
    /// <summary>登录凭据。</summary>
    public required string Password { get; init; }
}
