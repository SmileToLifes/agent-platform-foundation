namespace ModelGateway.Application.Contracts.Access;

/// <summary>请求主体对模型用量明细的管理权限。</summary>
public interface IUsageAccess
{
    /// <summary>可查看用量的工作空间，无权限时为空。</summary>
    Guid? WorkspaceId { get; }
}
