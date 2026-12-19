namespace BuildingBlocks.Core.Security;

/// <summary>向业务组件提供当前调用主体及数据隔离范围。</summary>
public interface IActorContextAccessor
{
    /// <summary>当前作用域的调用主体，未认证时使用匿名上下文。</summary>
    ActorContext Current { get; }
}
