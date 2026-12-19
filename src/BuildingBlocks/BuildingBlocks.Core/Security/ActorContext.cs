namespace BuildingBlocks.Core.Security;

/// <summary>记录本次操作的人员或应用身份及其隔离范围。</summary>
public sealed class ActorContext
{
    /// <summary>调用主体类别，如人员、应用或匿名主体。</summary>
    public required string ActorType { get; init; }

    /// <summary>已识别的主体标识，匿名时为空。</summary>
    public Guid? ActorId { get; init; }

    /// <summary>外部应用调用时关联的应用编码。</summary>
    public string? ApplicationCode { get; init; }

    /// <summary>当前操作限定的工作空间，未选择时为空。</summary>
    public Guid? WorkspaceId { get; init; }

    /// <summary>组织隔离范围，未指定组织时为空。</summary>
    public Guid? OrganizationId { get; init; }

    /// <summary>未绑定用户、应用和工作空间的匿名主体。</summary>
    public static ActorContext Anonymous { get; } = new ActorContext
    {
        ActorType = "anonymous",
        ActorId = null,
        ApplicationCode = null,
        WorkspaceId = null,
        OrganizationId = null
    };
}
