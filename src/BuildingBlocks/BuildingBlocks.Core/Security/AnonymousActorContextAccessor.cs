namespace BuildingBlocks.Core.Security;

/// <summary>为没有认证身份的作用域提供匿名主体。</summary>
public sealed class AnonymousActorContextAccessor : IActorContextAccessor
{
    /// <summary>当前作用域的调用主体，未认证时使用匿名上下文。</summary>
    public ActorContext Current => ActorContext.Anonymous;
}
