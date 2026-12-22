namespace Identity.Domain.Entities;

/// <summary>个人空间。</summary>
public sealed class PersonalWorkspace
{
    /// <summary>空间标识。</summary>
    public required Guid Id { get; init; }
    /// <summary>个人空间所有者。</summary>
    public required Guid OwnerId { get; init; }
}
