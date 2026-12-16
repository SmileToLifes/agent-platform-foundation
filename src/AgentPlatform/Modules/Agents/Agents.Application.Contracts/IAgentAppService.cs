namespace Agents.Application.Contracts;

/// <summary>智能体列表项，仅返回标识、编码、名称和状态。</summary>
/// <param name="Id">智能体唯一标识。</param>
/// <param name="Code">工作空间内未删除智能体的唯一编码。</param>
/// <param name="Name">智能体显示名称。</param>
/// <param name="Status">智能体当前业务状态。</param>
public sealed record AgentDto(Guid Id, string Code, string Name, string Status);

/// <summary>提供受当前主体权限约束的智能体查询。</summary>
public interface IAgentAppService
{
    /// <summary>查询当前主体在获准工作空间内拥有的智能体。</summary>
    /// <param name="cancellationToken">调用方传入的取消信号。</param>
    /// <returns>可见智能体列表，无有效读取范围时返回空列表并跳过仓储查询。</returns>
    Task<IReadOnlyList<AgentDto>> ListAsync(CancellationToken cancellationToken);
}

/// <summary>由宿主根据已认证身份和授权结果提供智能体可见范围。</summary>
public interface IAgentReadAccess
{
    /// <summary>当前主体获准读取的范围，无法确认身份或权限时为空。</summary>
    AgentReadScope? Current { get; }
}

/// <summary>本人智能体的读取边界，查询必须同时匹配工作空间与所有者。</summary>
/// <param name="WorkspaceId">资源所属工作空间标识。</param>
/// <param name="OwnerId">智能体所有者的用户标识。</param>
public sealed record AgentReadScope(Guid WorkspaceId, Guid OwnerId);
