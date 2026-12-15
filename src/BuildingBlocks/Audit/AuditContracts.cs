namespace AgentPlatform.BuildingBlocks.Audit;

public sealed record AuditEvent(
    string Action,
    string ResourceType,
    string? ResourceId,
    string Result,
    IReadOnlyDictionary<string, object?> Details);

public interface IAuditWriter
{
    Task WriteAsync(AuditEvent auditEvent, CancellationToken cancellationToken);
}
