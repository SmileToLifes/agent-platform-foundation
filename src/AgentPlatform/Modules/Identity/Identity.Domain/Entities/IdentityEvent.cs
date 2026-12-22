namespace Identity.Domain.Entities;

/// <summary>身份审计发件箱。</summary>
public sealed class IdentityEvent
{
    /// <summary>事件编号。</summary>
    public required Guid Id { get; init; }
    /// <summary>空间标识。</summary>
    public required Guid WorkspaceId { get; init; }
    /// <summary>操作账号。</summary>
    public required Guid UserId { get; init; }
    /// <summary>操作类型。</summary>
    public required string Action { get; init; }
    /// <summary>发生时间UTC。</summary>
    public required DateTimeOffset CreatedAt { get; init; }
}
