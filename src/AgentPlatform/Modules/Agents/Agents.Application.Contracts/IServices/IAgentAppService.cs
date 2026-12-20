using Agents.Application.Contracts.Dtos;

namespace Agents.Application.Contracts.IServices;

/// <summary>提供受当前主体权限约束的智能体查询。</summary>
public interface IAgentAppService
{
    /// <summary>查询当前主体在获准工作空间内拥有的智能体。</summary>
    /// <param name="cancellationToken">调用方传入的取消信号。</param>
    /// <returns>可见智能体列表，无有效读取范围时返回空列表并跳过仓储查询。</returns>
    Task<IReadOnlyList<AgentDto>> ListAsync(CancellationToken cancellationToken);
}
