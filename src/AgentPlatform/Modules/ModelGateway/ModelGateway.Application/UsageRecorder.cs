using ModelGateway.Application.Contracts;
using ModelGateway.Domain;

namespace ModelGateway.Application;

/// <summary>校验用量并保留供应商缺失值，避免将未知量当作免费调用。</summary>
public sealed class UsageRecorder : IUsageRecorder
{
    /// <summary>用量事实仓储。</summary>
    private readonly IModelCallRepository _store;

    /// <summary>初始化UsageRecorder。</summary>
    /// <param name="store">用量事实仓储。</param>
    public UsageRecorder(IModelCallRepository store)
    {
        _store = store;
    }

    /// <inheritdoc />
    public Task RecordAsync(RecordUsageRequest request, CancellationToken cancellationToken)
    {
        request.Call.Validate();
        var input = request.Input < 0 ? null : request.Input;
        var output = request.Output < 0 ? null : request.Output;
        var node = request.Call.Node;
        return _store.AppendAsync(new ModelCall
        {
            WorkspaceId = request.Call.WorkspaceId,
            CallId = request.Call.CallId,
            ExecutionId = request.Call.ExecutionId,
            AgentId = node.AgentId,
            AgentName = node.AgentName,
            VersionId = request.Call.VersionId,
            NodeId = node.NodeId,
            NodeName = node.NodeName,
            ModelId = node.ModelId,
            ModelName = node.ModelName,
            ModelRevisionId = node.ModelRevisionId,
            StartedAt = request.Started.ToUniversalTime(),
            Success = request.Success,
            InputTokens = input,
            OutputTokens = output,
            TotalTokens = request.Total is >= 0 ? request.Total : checked(input + output)
        }, cancellationToken);
    }
}
