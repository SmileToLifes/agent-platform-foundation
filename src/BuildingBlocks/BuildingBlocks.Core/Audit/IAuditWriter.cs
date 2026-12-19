namespace BuildingBlocks.Core.Audit;

/// <summary>提供审计事件的写入契约。</summary>
public interface IAuditWriter
{
    /// <summary>写入经过脱敏的审计事件。</summary>
    /// <param name="auditEvent">要保存的资源操作和脱敏详情。</param>
    /// <param name="cancellationToken">调用方传入的取消信号。</param>
    /// <returns>表示审计写入完成的任务。</returns>
    Task WriteAsync(AuditEvent auditEvent, CancellationToken cancellationToken);
}
