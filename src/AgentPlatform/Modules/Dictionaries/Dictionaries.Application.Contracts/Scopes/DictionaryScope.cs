namespace Dictionaries.Application.Contracts.Scopes;

/// <summary>可信工作空间权限。</summary>
public sealed class DictionaryScope
{
    /// <summary>工作空间。</summary>
    public required Guid WorkspaceId { get; init; }

    /// <summary>当前主体。</summary>
    public required Guid ActorId { get; init; }

    /// <summary>是否允许维护。</summary>
    public required bool CanManage { get; init; }
}
