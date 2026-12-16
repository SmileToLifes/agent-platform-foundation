namespace Agents.Domain.Repositories;

/// <summary>定义智能体聚合的读取契约，不向调用者暴露数据库查询对象。</summary>
public interface IAgentRepository
{
    /// <summary>同时按工作空间和所有者筛选未删除的智能体。</summary>
    /// <param name="workspaceId">资源所属工作空间标识。</param>
    /// <param name="ownerId">智能体所有者的用户标识。</param>
    /// <param name="cancellationToken">调用方传入的取消信号。</param>
    /// <returns>按智能体编码升序排列的只读结果。</returns>
    Task<IReadOnlyList<Agent>> ListOwnedAsync(
        Guid workspaceId, Guid ownerId, CancellationToken cancellationToken);
}
