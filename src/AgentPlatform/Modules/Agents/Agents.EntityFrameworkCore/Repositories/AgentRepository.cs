using Agents.Domain;
using Agents.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Agents.EntityFrameworkCore.Repositories;

/// <summary>通过 EF Core 执行带工作空间和所有者条件的只读查询。</summary>
/// <param name="context">当前作用域的智能体数据库上下文。</param>
internal sealed class AgentRepository(AgentsDbContext context) : IAgentRepository
{
    /// <summary>同时按工作空间和所有者筛选未删除的智能体。</summary>
    /// <param name="workspaceId">资源所属工作空间标识。</param>
    /// <param name="ownerId">智能体所有者的用户标识。</param>
    /// <param name="cancellationToken">调用方传入的取消信号。</param>
    /// <returns>按智能体编码升序排列的只读结果。</returns>
    public async Task<IReadOnlyList<Agent>> ListOwnedAsync(
        Guid workspaceId, Guid ownerId, CancellationToken cancellationToken) =>
        await context.Agents.AsNoTracking()
            .Where(a => a.WorkspaceId == workspaceId && a.OwnerId == ownerId && a.DeletedAt == null)
            .OrderBy(a => a.Code)
            .ToListAsync(cancellationToken);
}
