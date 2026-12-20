using Agents.Application.Contracts.Access;
using Agents.Application.Contracts.Dtos;
using Agents.Application.Contracts.IServices;
using Agents.Domain.Criteria;
using Agents.Domain.IRepositories;

namespace Agents.Application.Services;

/// <summary>检查读取范围后查询仓储，并将领域对象映射为列表项。</summary>
internal sealed class AgentAppService : IAgentAppService
{
    /// <summary>当前请求可用的智能体读取范围。</summary>
    private readonly IAgentReadAccess _access;
    /// <summary>按范围查询智能体的领域仓储。</summary>
    private readonly IAgentRepository _repository;

    /// <summary>初始化AgentAppService。</summary>
    /// <param name="access">当前请求可用的智能体读取范围。</param>
    /// <param name="repository">按范围查询智能体的领域仓储。</param>
    public AgentAppService(IAgentReadAccess access, IAgentRepository repository)
    {
        _access = access;
        _repository = repository;
    }

    /// <summary>查询当前主体在获准工作空间内拥有的智能体。</summary>
    /// <param name="cancellationToken">调用方传入的取消信号。</param>
    /// <returns>可见智能体列表，无有效读取范围时返回空列表并跳过仓储查询。</returns>
    public async Task<IReadOnlyList<AgentDto>> ListAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var scope = _access.Current;
        if (scope is null || scope.WorkspaceId == Guid.Empty || scope.OwnerId == Guid.Empty)
            return [];

        var agents = await _repository.ListOwnedAsync(new OwnedAgentCriteria { WorkspaceId = scope.WorkspaceId, OwnerId = scope.OwnerId }, cancellationToken);
        return agents.Select(a => new AgentDto { Id = a.Id, Code = a.Code, Name = a.Name, Status = a.Status }).ToArray();
    }
}
