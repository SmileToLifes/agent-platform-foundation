using ModelGateway.Application.Contracts.Requests;
using ModelGateway.Application.Contracts.Results;

namespace ModelGateway.Application.Contracts.Gateways;

/// <summary>单轮模型决策契约，执行工具的权限保留在平台。</summary>
public interface IModelGateway
{
    /// <summary>依据智能体职责、问题、候选及此前结果生成下一步。</summary>
    /// <param name="request">单轮模型决策输入。</param>
    /// <param name="cancellationToken">取消信号。</param>
    /// <returns>最终回答或待验证的工具请求。</returns>
    Task<ModelDecisionResult> DecideAsync(ModelDecisionRequest request, CancellationToken cancellationToken);
}
