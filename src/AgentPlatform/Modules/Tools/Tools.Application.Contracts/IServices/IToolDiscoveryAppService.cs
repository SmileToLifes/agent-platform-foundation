using Tools.Application.Contracts.Requests;
using Tools.Application.Contracts.Sessions;

namespace Tools.Application.Contracts.IServices;

/// <summary>统一发现入口，禁止模型直接使用原始服务目录。</summary>
public interface IToolDiscoveryAppService
{
    /// <summary>根据版本策略、授权范围和文本相关性冻结候选集合。</summary>
    /// <param name="request">工具发现条件。</param>
    /// <param name="cancellationToken">取消信号。</param>
    /// <returns>当前执行独占的工具会话。</returns>
    Task<IToolSession> OpenAsync(ToolDiscoveryRequest request, CancellationToken cancellationToken);
}
