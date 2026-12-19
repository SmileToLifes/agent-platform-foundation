namespace BuildingBlocks.Core.Audit;

/// <summary>描述一次受审计的资源操作及其结果。</summary>
public sealed class AuditEvent
{
    /// <summary>受审计的操作名称。</summary>
    public required string Action { get; init; }

    /// <summary>操作涉及的资源类型。</summary>
    public required string ResourceType { get; init; }

    /// <summary>资源标识，未定位到具体对象时为空。</summary>
    public string? ResourceId { get; init; }

    /// <summary>操作结果，如成功或拒绝。</summary>
    public required string Result { get; init; }

    /// <summary>经过脱敏的补充审计字段。</summary>
    public required IReadOnlyDictionary<string, object?> Details { get; init; }
}
