namespace Identity.Application.Contracts.Sessions;

/// <summary>个人空间会话。</summary>
public sealed class PersonalSession
{
    /// <summary>平台账号。</summary>
    public required Guid UserId { get; init; }
    /// <summary>个人空间标识。</summary>
    public required Guid WorkspaceId { get; init; }
}
