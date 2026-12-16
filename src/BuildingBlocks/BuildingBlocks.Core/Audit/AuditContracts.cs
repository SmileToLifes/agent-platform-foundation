namespace BuildingBlocks.Core.Audit;

/// <summary>描述一次受审计的资源操作及其结果。</summary>
/// <param name="Action">受审计的操作名称。</param>
/// <param name="ResourceType">操作涉及的资源类型。</param>
/// <param name="ResourceId">资源标识，未定位到具体对象时为空。</param>
/// <param name="Result">操作结果，如成功或拒绝。</param>
/// <param name="Details">经过脱敏的补充审计字段。</param>
public sealed record AuditEvent(
    string Action,
    string ResourceType,
    string? ResourceId,
    string Result,
    IReadOnlyDictionary<string, object?> Details);

/// <summary>提供审计事件的写入契约。</summary>
public interface IAuditWriter
{
    /// <summary>写入经过脱敏的审计事件。</summary>
    /// <param name="auditEvent">要保存的资源操作和脱敏详情。</param>
    /// <param name="cancellationToken">调用方传入的取消信号。</param>
    /// <returns>表示审计写入完成的任务。</returns>
    Task WriteAsync(AuditEvent auditEvent, CancellationToken cancellationToken);
}
