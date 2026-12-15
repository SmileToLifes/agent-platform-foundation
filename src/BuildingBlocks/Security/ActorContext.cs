namespace AgentPlatform.BuildingBlocks.Security;

public sealed record ActorContext(
    string ActorType,
    Guid? ActorId,
    string? ApplicationCode,
    Guid? WorkspaceId,
    Guid? OrganizationId)
{
    public static ActorContext Anonymous { get; } = new("anonymous", null, null, null, null);
}

public interface IActorContextAccessor
{
    ActorContext Current { get; }
}

public sealed class AnonymousActorContextAccessor : IActorContextAccessor
{
    public ActorContext Current => ActorContext.Anonymous;
}
