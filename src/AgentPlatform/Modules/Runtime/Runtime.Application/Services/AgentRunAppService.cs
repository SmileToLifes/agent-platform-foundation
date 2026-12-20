using ModelGateway.Application.Contracts.Contexts;
using ModelGateway.Application.Contracts.Dtos;
using ModelGateway.Application.Contracts.Gateways;
using ModelGateway.Application.Contracts.Requests;
using Runtime.Application.Contracts.Dtos;
using Runtime.Application.Contracts.IServices;
using Runtime.Application.Contracts.Requests;
using Runtime.Application.Contracts.Results;
using Tools.Application.Contracts.IServices;
using Tools.Application.Contracts.Requests;

namespace Runtime.Application.Services;

/// <summary>受控的只读智能体执行循环，单次运行不跨进程恢复。</summary>
public sealed class AgentRunAppService : IAgentRunAppService
{
    /// <summary>当前版本的模型决策服务。</summary>
    private readonly IModelGateway _gateway;
    /// <summary>授权工具发现入口。</summary>
    private readonly IToolDiscoveryAppService _discovery;

    /// <summary>初始化 AgentRunAppService。</summary>
    /// <param name="gateway">当前版本的模型决策服务。</param>
    /// <param name="discovery">授权工具发现入口。</param>
    public AgentRunAppService(IModelGateway gateway, IToolDiscoveryAppService discovery)
    {
        _gateway = gateway;
        _discovery = discovery;
    }

    /// <summary>执行受信版本快照，限制总时长、重复选取与调用次数。</summary>
    /// <param name="request">智能体执行参数。</param>
    /// <param name="cancellationToken">宿主取消信号。</param>
    /// <returns>最终回答及成功调用的修订轨迹。</returns>
    public async Task<AgentRunResult> RunAsync(AgentRunRequest request, CancellationToken cancellationToken)
    {
        if (request.MaxCalls is < 0 or > 8) throw new ArgumentOutOfRangeException(nameof(request.MaxCalls));
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(60));
        var token = deadline.Token;
        var session = await _discovery.OpenAsync(new ToolDiscoveryRequest
        {
            Scope = request.Scope,
            Policy = request.Policy,
            Description = request.Description,
            Question = request.Question
        }, token);
        var remaining = session.Candidates.ToDictionary(t => t.Name, StringComparer.Ordinal);
        var history = new List<ToolExchangeDto>();
        var trace = new List<ToolTraceDto>();
        while (true)
        {
            token.ThrowIfCancellationRequested();
            var tools = history.Count >= request.MaxCalls ? Array.Empty<ModelToolDto>() :
                remaining.Values.Select(t => new ModelToolDto { Name = t.Name, Description = t.Description }).ToArray();
            // 每轮实际推理独立计量，同一轮工具回传不再额外收费。
            var invocation = new ModelInvocationContext
            {
                WorkspaceId = request.Scope.WorkspaceId,
                ExecutionId = request.Scope.ExecutionId,
                VersionId = request.Scope.VersionId,
                CallId = Guid.CreateVersion7(),
                Node = request.Node
            };
            var step = await _gateway.DecideAsync(new ModelDecisionRequest
            {
                Invocation = invocation,
                Description = request.Description,
                Question = request.Question,
                Tools = tools,
                History = history.AsReadOnly()
            }, token);
            token.ThrowIfCancellationRequested();
            if (step.Name is null && step.CallId is null && !string.IsNullOrWhiteSpace(step.Text))
                return new AgentRunResult { Answer = step.Text, Calls = trace.AsReadOnly() };

            if (history.Count >= request.MaxCalls || string.IsNullOrWhiteSpace(step.Name) ||
                string.IsNullOrWhiteSpace(step.CallId) || history.Any(h => h.CallId == step.CallId) ||
                !remaining.Remove(step.Name, out var tool))
                throw new InvalidOperationException("调用超限、重复或未命中候选工具。");

            var result = await session.InvokeAsync(new ToolInvocationRequest { Name = step.Name }, token);
            if (result.Length > 8192) throw new InvalidOperationException("工具返回内容过长。");
            history.Add(new ToolExchangeDto { CallId = step.CallId, Name = step.Name, Result = result });
            trace.Add(new ToolTraceDto { Name = step.Name, Revision = tool.Revision, CallId = step.CallId });
        }
    }
}
