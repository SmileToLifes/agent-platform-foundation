using Runtime.Application.Contracts.Requests;
using Runtime.Application.Contracts.Results;

namespace Runtime.Application.Contracts.IServices;

/// <summary>按发布时冻结的策略执行一次智能体请求。</summary>
public interface IAgentRunAppService
{
    /// <summary>运行受限工具循环并返回回答和调用轨迹。</summary>
    /// <param name="request">当前执行的可信参数。</param>
    /// <param name="cancellationToken">调用方的取消信号。</param>
    /// <returns>执行结果。</returns>
    Task<AgentRunResult> RunAsync(AgentRunRequest request, CancellationToken cancellationToken);
}
