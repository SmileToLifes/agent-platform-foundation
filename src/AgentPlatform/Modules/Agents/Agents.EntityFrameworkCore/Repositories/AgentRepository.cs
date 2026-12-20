using Agents.Domain.Criteria;
using Agents.Domain.Entities;
using Agents.Domain.IRepositories;
using Agents.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Agents.EntityFrameworkCore.Repositories;

/// <summary>通过 EF Core 执行带工作空间和所有者条件的只读查询。</summary>
internal sealed class AgentRepository : IAgentRepository
{
    /// <summary>当前作用域的智能体数据库上下文。</summary>
    private readonly AgentsDbContext _context;

    /// <summary>初始化AgentRepository。</summary>
    /// <param name="context">当前作用域的智能体数据库上下文。</param>
    public AgentRepository(AgentsDbContext context)
    {
        _context = context;
    }

    /// <summary>同时按工作空间和所有者筛选未删除的智能体。</summary>
    /// <param name="request">智能体归属范围。</param>
    /// <param name="cancellationToken">调用方传入的取消信号。</param>
    /// <returns>按智能体编码升序排列的只读结果。</returns>
    public async Task<IReadOnlyList<Agent>> ListOwnedAsync(OwnedAgentCriteria request, CancellationToken cancellationToken) =>
        await _context.Agents.AsNoTracking()
            .Where(a => a.WorkspaceId == request.WorkspaceId && a.OwnerId == request.OwnerId && a.DeletedAt == null)
            .OrderBy(a => a.Code)
            .ToListAsync(cancellationToken);
}
