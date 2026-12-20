using ModelGateway.Domain.Criteria;
using ModelGateway.Domain.Entities;
using ModelGateway.Domain.Projections;

namespace ModelGateway.Domain.IRepositories;

/// <summary>用量事实写入和受限查询接口。</summary>
public interface IModelCallRepository
{
    /// <summary>仅保存同一调用标识的首条事实。</summary>
    /// <param name="call">不可变计量记录。</param>
    /// <param name="cancellationToken">取消信号。</param>
    /// <returns>存储任务。</returns>
    Task AppendAsync(ModelCall call, CancellationToken cancellationToken);

    /// <summary>先限定工作空间、时间及可选筛选，再聚合。</summary>
    /// <param name="request">用量事实查询范围。</param>
    /// <param name="cancellationToken">取消信号。</param>
    /// <returns>按来源汇总的记录。</returns>
    Task<List<UsageBucket>> ReadAsync(UsageReadCriteria request, CancellationToken cancellationToken);
}
