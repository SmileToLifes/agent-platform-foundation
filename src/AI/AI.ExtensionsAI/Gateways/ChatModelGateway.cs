using ModelGateway.Application.Contracts.Gateways;
using ModelGateway.Application.Contracts.IServices;
using ModelGateway.Application.Contracts.Requests;
using ModelGateway.Application.Contracts.Results;
using System.Text.Json;
using Microsoft.Extensions.AI;

namespace AI.ExtensionsAI.Gateways;

/// <summary>将平台单轮决策映射为 Microsoft.Extensions.AI 消息，仅提供声明，不自动执行函数。</summary>
public sealed class ChatModelGateway : IModelGateway
{
    /// <summary>宿主为当前模型修订绑定的客户端。</summary>
    private readonly IChatClient _client;
    /// <summary>每轮请求都必须记录用量，包含取消和失败。</summary>
    private readonly IUsageRecordingAppService _usage;

    /// <summary>初始化ChatModelGateway。</summary>
    /// <param name="client">宿主为当前模型修订绑定的客户端。</param>
    /// <param name="usage">每轮请求都必须记录用量，包含取消和失败。</param>
    public ChatModelGateway(IChatClient client, IUsageRecordingAppService usage)
    {
        _client = client;
        _usage = usage;
    }

    /// <summary>工具不接收任何由模型提供的业务参数。</summary>
    private static readonly JsonElement EmptySchema = JsonSerializer.SerializeToElement(
        new { type = "object", properties = new { }, additionalProperties = false });

    /// <summary>将对话历史和候选工具发送给模型，解析本轮决策并记录用量。</summary>
    /// <param name="request">本轮调用归属、对话历史和工具声明。</param>
    /// <param name="cancellationToken">请求取消信号。</param>
    /// <returns>模型回复或请求调用的工具。</returns>
    public async Task<ModelDecisionResult> DecideAsync(ModelDecisionRequest request, CancellationToken cancellationToken)
    {
        var messages = new List<ChatMessage>
        {
            new(ChatRole.System, request.Description),
            new(ChatRole.User, request.Question)
        };
        foreach (var exchange in request.History)
        {
            messages.Add(new(ChatRole.Assistant,
                [new FunctionCallContent(exchange.CallId, exchange.Name, new Dictionary<string, object?>())]));
            messages.Add(new(ChatRole.Tool, [new FunctionResultContent(exchange.CallId, exchange.Result)]));
        }

        var options = new ChatOptions { AllowMultipleToolCalls = false };
        if (request.Tools.Count > 0)
            options.Tools = request.Tools.Select(t => (AITool)AIFunctionFactory.CreateDeclaration(
                t.Name, t.Description, EmptySchema)).ToList();

        request.Invocation.Validate();
        cancellationToken.ThrowIfCancellationRequested();
        var started = DateTimeOffset.UtcNow;
        UsageDetails? counts = null;
        var success = false;
        try
        {
            var response = await _client.GetResponseAsync(messages, options, cancellationToken);
            counts = response.Usage;
            var decision = Parse(response);
            success = true;
            return decision;
        }
        finally
        {
            // 用户断开后仍需保存已产生的消耗，写入失败不能静默忽略。
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            await _usage.RecordAsync(new RecordUsageRequest
            {
                Call = request.Invocation,
                Started = started,
                Success = success,
                Input = counts?.InputTokenCount,
                Output = counts?.OutputTokenCount,
                Total = counts?.TotalTokenCount
            }, timeout.Token);
        }
    }

    /// <summary>解析单步模型输出，拒绝不受支持的工具请求。</summary>
    /// <param name="response">模型返回结果。</param>
    /// <returns>文本或单次函数调用。</returns>
    private static ModelDecisionResult Parse(ChatResponse response)
    {
        var calls = response.Messages.SelectMany(m => m.Contents).OfType<FunctionCallContent>().ToArray();
        if (calls.Length == 0) return new ModelDecisionResult { Text = response.Text };
        if (calls.Length != 1 || calls[0].Arguments?.Count > 0 || calls[0].Exception is not null)
            throw new InvalidOperationException("当前版本仅允许单次无参工具请求。");
        return new ModelDecisionResult { Text = null, Name = calls[0].Name, CallId = calls[0].CallId };
    }
}
