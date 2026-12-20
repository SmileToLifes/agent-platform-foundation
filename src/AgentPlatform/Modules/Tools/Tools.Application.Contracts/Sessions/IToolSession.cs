using Tools.Application.Contracts.Definitions;
using Tools.Application.Contracts.Requests;

namespace Tools.Application.Contracts.Sessions;

/// <summary>单次执行的候选集合及受控派发入口。</summary>
public interface IToolSession
{
    /// <summary>本次执行可以向模型声明的候选快照。</summary>
    IReadOnlyList<ToolDefinition> Candidates { get; }

    /// <summary>按候选别名复核授权并调用绑定的工具。</summary>
    /// <param name="request">工具调用参数。</param>
    /// <param name="cancellationToken">取消信号。</param>
    /// <returns>工具返回文本。</returns>
    Task<string> InvokeAsync(ToolInvocationRequest request, CancellationToken cancellationToken);
}
