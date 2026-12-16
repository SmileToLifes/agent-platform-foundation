namespace BuildingBlocks.Core.Messaging;

/// <summary>随业务变更保存的待投递事件，供后台发布器读取。</summary>
/// <param name="AggregateType">产生事件的聚合类型。</param>
/// <param name="AggregateId">产生事件的聚合标识。</param>
/// <param name="EventType">供订阅方识别事件的类型名称。</param>
/// <param name="PayloadJson">供消费者解析的 JSON 事件内容。</param>
/// <param name="OccurredAt">业务事件发生时间（UTC）。</param>
public sealed record OutboxMessage(
    string AggregateType,
    string AggregateId,
    string EventType,
    string PayloadJson,
    DateTimeOffset OccurredAt);

/// <summary>约定如何在业务事务中持久化待投递事件。</summary>
public interface IOutboxWriter
{
    /// <summary>将事件加入当前业务事务的发件表。</summary>
    /// <param name="message">随本地业务变更保存的事件。</param>
    /// <param name="cancellationToken">调用方传入的取消信号。</param>
    /// <returns>表示入队操作完成的任务，消息仍需后台发布。</returns>
    Task EnqueueAsync(OutboxMessage message, CancellationToken cancellationToken);
}
