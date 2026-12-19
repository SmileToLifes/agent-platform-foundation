namespace BuildingBlocks.Core.Messaging;

/// <summary>随业务变更保存的待投递事件，供后台发布器读取。</summary>
public sealed class OutboxMessage
{
    /// <summary>产生事件的聚合类型。</summary>
    public required string AggregateType { get; init; }

    /// <summary>产生事件的聚合标识。</summary>
    public required string AggregateId { get; init; }

    /// <summary>供订阅方识别事件的类型名称。</summary>
    public required string EventType { get; init; }

    /// <summary>供消费者解析的 JSON 事件内容。</summary>
    public required string PayloadJson { get; init; }

    /// <summary>业务事件发生时间（UTC）。</summary>
    public required DateTimeOffset OccurredAt { get; init; }
}
