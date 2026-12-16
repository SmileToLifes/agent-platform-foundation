namespace BuildingBlocks.Core.Security;

/// <summary>记录本次操作的人员或应用身份及其隔离范围。</summary>
/// <param name="ActorType">调用主体类别，如人员、应用或匿名主体。</param>
/// <param name="ActorId">已识别的主体标识，匿名时为空。</param>
/// <param name="ApplicationCode">外部应用调用时关联的应用编码。</param>
/// <param name="WorkspaceId">当前操作限定的工作空间，未选择时为空。</param>
/// <param name="OrganizationId">组织隔离范围，未指定组织时为空。</param>
public sealed record ActorContext(
    string ActorType,
    Guid? ActorId,
    string? ApplicationCode,
    Guid? WorkspaceId,
    Guid? OrganizationId)
{
    /// <summary>未绑定用户、应用和工作空间的匿名主体。</summary>
    public static ActorContext Anonymous { get; } = new("anonymous", null, null, null, null);
}

/// <summary>向业务组件提供当前调用主体及数据隔离范围。</summary>
public interface IActorContextAccessor
{
    /// <summary>当前作用域的调用主体，未认证时使用匿名上下文。</summary>
    ActorContext Current { get; }
}

/// <summary>为没有认证身份的作用域提供匿名主体。</summary>
public sealed class AnonymousActorContextAccessor : IActorContextAccessor
{
    /// <summary>当前作用域的调用主体，未认证时使用匿名上下文。</summary>
    public ActorContext Current => ActorContext.Anonymous;
}
