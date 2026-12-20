using Tools.Application.Contracts.Requests;

namespace Tools.Application.Contracts.Access;

/// <summary>按主体、工作空间和工具修订检查当前有效授权，包括启停和撤权。</summary>
public interface IToolAccess
{
    /// <summary>发现和派发时分别检查，禁止沿用上一次授权结果。</summary>
    /// <param name="request">工具授权检查条件。</param>
    /// <param name="cancellationToken">取消信号。</param>
    /// <returns>是否允许调用并把结果提供给当前模型。</returns>
    Task<bool> AllowsAsync(ToolAccessRequest request, CancellationToken cancellationToken);
}
