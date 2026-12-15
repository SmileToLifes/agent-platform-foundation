namespace AgentPlatform.BuildingBlocks.Messaging;

public sealed record OutboxMessage(
    string AggregateType,
    string AggregateId,
    string EventType,
    string PayloadJson,
    DateTimeOffset OccurredAt);

public interface IOutboxWriter
{
    Task EnqueueAsync(OutboxMessage message, CancellationToken cancellationToken);
}
