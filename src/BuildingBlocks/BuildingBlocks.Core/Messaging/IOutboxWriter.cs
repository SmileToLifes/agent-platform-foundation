namespace BuildingBlocks.Core.Messaging;

/// <summary>约定如何在业务事务中持久化待投递事件。</summary>
public interface IOutboxWriter
{
    /// <summary>将事件加入当前业务事务的发件表。</summary>
    /// <param name="message">随本地业务变更保存的事件。</param>
    /// <param name="cancellationToken">调用方传入的取消信号。</param>
    /// <returns>表示入队操作完成的任务，消息仍需后台发布。</returns>
    Task EnqueueAsync(OutboxMessage message, CancellationToken cancellationToken);
}
