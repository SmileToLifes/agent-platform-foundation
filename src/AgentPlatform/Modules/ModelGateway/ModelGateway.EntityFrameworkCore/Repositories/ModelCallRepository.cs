using ModelGateway.Domain.Criteria;
using ModelGateway.Domain.Entities;
using ModelGateway.Domain.IRepositories;
using ModelGateway.Domain.Projections;
using ModelGateway.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ModelGateway.EntityFrameworkCore.Repositories;

/// <summary>独立保存每笔调用，统计查询仅返回数据库聚合行。</summary>
public sealed class ModelCallRepository : IModelCallRepository
{
    /// <summary>当前作用域模型网关上下文。</summary>
    private readonly ModelGatewayDbContext _db;

    /// <summary>初始化ModelCallRepository。</summary>
    /// <param name="db">当前作用域模型网关上下文。</param>
    public ModelCallRepository(ModelGatewayDbContext db)
    {
        _db = db;
    }

    /// <summary>追加模型调用记录，重复上报时核对已保存的调用内容。</summary>
    /// <param name="call">待持久化的单轮调用事实。</param>
    /// <param name="cancellationToken">请求取消信号。</param>
    /// <returns>写入或确认已有记录的任务。</returns>
    public async Task AppendAsync(ModelCall call, CancellationToken cancellationToken)
    {
        var entry = _db.Add(call);
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // 只接受相同事实的重复投递，其他写入错误及标识冲突原样上抛。
            var saved = await _db.Set<ModelCall>().AsNoTracking().SingleOrDefaultAsync(
                x => x.WorkspaceId == call.WorkspaceId && x.CallId == call.CallId, cancellationToken);
            if (saved is null || saved with { StartedAt = call.StartedAt } != call ||
                (saved.StartedAt - call.StartedAt).Duration().Ticks >= 10) throw;
        }
        finally
        {
            entry.State = EntityState.Detached;
        }
    }

    /// <summary>按空间和时间筛选调用，在数据库中分组统计用量。</summary>
    /// <param name="request">时间区间、工作空间和可选的模型及智能体标识。</param>
    /// <param name="cancellationToken">请求取消信号。</param>
    /// <returns>按模型、智能体版本和节点归集的统计结果。</returns>
    public Task<List<UsageBucket>> ReadAsync(UsageReadCriteria request, CancellationToken cancellationToken)
    {
        var query = _db.Set<ModelCall>().AsNoTracking().Where(x =>
            x.WorkspaceId == request.Workspace && x.StartedAt >= request.Start && x.StartedAt < request.End);
        if (request.Model.HasValue) query = query.Where(x => x.ModelId == request.Model.Value);
        if (request.Agent.HasValue) query = query.Where(x => x.AgentId == request.Agent.Value);
        return query.GroupBy(x => new
        {
            x.ModelId,
            x.ModelName,
            x.AgentId,
            x.AgentName,
            x.VersionId,
            x.NodeId,
            x.NodeName
        })
            .Select(g => new UsageBucket
            {
                Model = g.Key.ModelId,
                ModelName = g.Key.ModelName,
                Agent = g.Key.AgentId,
                AgentName = g.Key.AgentName,
                Version = g.Key.VersionId,
                Node = g.Key.NodeId,
                NodeName = g.Key.NodeName,
                Last = g.Max(x => x.StartedAt),
                Calls = g.LongCount(),
                Failures = g.LongCount(x => !x.Success),
                Input = g.Any(x => x.InputTokens != null) ? g.Sum(x => x.InputTokens) : null,
                Output = g.Any(x => x.OutputTokens != null) ? g.Sum(x => x.OutputTokens) : null,
                Total = g.Any(x => x.TotalTokens != null) ? g.Sum(x => x.TotalTokens) : null,
                Missing = g.LongCount(x => x.TotalTokens == null)
            }).ToListAsync(cancellationToken);
    }
}
