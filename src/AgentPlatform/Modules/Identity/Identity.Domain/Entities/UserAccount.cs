namespace Identity.Domain.Entities;

/// <summary>平台账户。</summary>
public sealed class UserAccount
{
    /// <summary>用户标识。</summary>
    public required Guid Id { get; init; }
    /// <summary>允许登录。</summary>
    public required bool IsEnabled { get; init; }
}
