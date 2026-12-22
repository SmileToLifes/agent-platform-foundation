using AI.ExtensionsAI.Gateways;
using ModelGateway.Application.Contracts.Contexts;
using ModelGateway.Application.Contracts.Dtos;
using ModelGateway.Application.Contracts.IServices;
using ModelGateway.Application.Contracts.Requests;
using Runtime.Application.Contracts.Requests;
using Runtime.Application.Services;
using Tools.Application.Contracts.Access;
using Tools.Application.Contracts.Bindings;
using Tools.Application.Contracts.Definitions;
using Tools.Application.Contracts.Enums;
using Tools.Application.Contracts.Policies;
using Tools.Application.Contracts.Requests;
using Tools.Application.Contracts.Scopes;
using Tools.Application.Services;
using Tools.Mcp.Bindings;
using Tools.Mcp.Options;
using System.Collections.Immutable;
using System.IO.Pipelines;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using Xunit;

namespace Architecture.Tests;

/// <summary>验证候选策略、执行时授权与真实 MCP 协议交互。</summary>
public sealed class AgentToolTests
{
    /// <summary>供执行循环验证计量归属的模型节点。</summary>
    private readonly ModelNodeDto _node = new ModelNodeDto
    {
        AgentId = Guid.NewGuid(),
        AgentName = "课程助手",
        NodeId = "answer",
        NodeName = "组织回答",
        ModelId = Guid.NewGuid(),
        ModelName = "测试模型",
        ModelRevisionId = Guid.NewGuid()
    };

    /// <summary>收集当前测试的物理请求。</summary>
    private readonly Meter _meter = new();

    /// <summary>替代数据库的计量记录器。</summary>
    private sealed class Meter : IUsageRecordingAppService
    {
        /// <summary>测试中已记录的模型调用。</summary>
        public List<ModelInvocationContext> Calls { get; } = [];

        /// <summary>逐次保留供应商用量和决策状态以供核对。</summary>
        public List<(bool Success, long? Input, long? Output, long? Total)> Counts { get; } = [];

        /// <summary>收集每轮调用的归属、执行结果及 Token 数量供测试断言。</summary>
        /// <param name="request">测试网关上报的调用用量。</param>
        /// <param name="cancellationToken">请求取消信号。</param>
        /// <returns>采集完成的任务。</returns>
        public Task RecordAsync(RecordUsageRequest request, CancellationToken cancellationToken)
        {
            Calls.Add(request.Call);
            Counts.Add((request.Success, request.Input, request.Output, request.Total));
            return Task.CompletedTask;
        }
    }

    /// <summary>各用例独占的工作空间、主体、版本和执行。</summary>
    private readonly ExecutionScope _scope = new ExecutionScope
    {
        WorkspaceId = Guid.NewGuid(),
        ActorId = Guid.NewGuid(),
        VersionId = Guid.NewGuid(),
        ExecutionId = Guid.NewGuid()
    };

    /// <summary>仅动态发现教学工具。</summary>
    private static readonly ToolExecutionPolicy Automatic = new ToolExecutionPolicy
    {
        Mode = ToolMode.Automatic,
        Fixed = ImmutableDictionary<string, string>.Empty,
        Categories = ["teaching"]
    };

    /// <summary>创建仅供测试的已审核工具。</summary>
    /// <param name="request">调用别名。</param>
    /// <returns>当前工作空间的工具描述。</returns>
    private ToolDefinition Define(ToolInvocationRequest request) => new ToolDefinition
    {
        WorkspaceId = _scope.WorkspaceId,
        Name = request.Name,
        Revision = "v1",
        Category = "teaching",
        Description = "查询课程",
        Keywords = ["课程"],
        ApprovedReadOnly = true
    };

    /// <summary>手动模式只选固定修订，混合模式禁止同名漂移，自动模式限制分类、工作空间和审批状态。</summary>
    /// <returns>验证三种策略的测试任务。</returns>
    [Fact]
    public async Task PoliciesRespectScopeAndVersion()
    {
        var tools = new ToolDiscoveryAppService([
            new Local(Define(new ToolInvocationRequest { Name = "fixed" }) with { Category = "personal" }),
            new Local(Define(new ToolInvocationRequest { Name = "wrong" }) with { WorkspaceId = Guid.NewGuid() }),
            new Local(Define(new ToolInvocationRequest { Name = "write" }) with { ApprovedReadOnly = false }),
            new Local(Define(new ToolInvocationRequest { Name = "course" })), new Local(Define(new ToolInvocationRequest { Name = "drift" }) with { Revision = "v2" })
        ], new Access());
        var pins = ImmutableDictionary<string, string>.Empty.Add("fixed", "v1").Add("drift", "v1");
        var hybrid = Automatic with { Mode = ToolMode.Hybrid, Fixed = pins };
        var manual = await tools.OpenAsync(new ToolDiscoveryRequest
        {
            Scope = _scope,
            Policy = hybrid with { Mode = ToolMode.Manual },
            Description = "",
            Question = "课程"
        }, default);
        Assert.Equal("fixed", Assert.Single(manual.Candidates).Name);
        var both = await tools.OpenAsync(new ToolDiscoveryRequest { Scope = _scope, Policy = hybrid, Description = "课程助手", Question = "查询" }, default);
        Assert.Equal(["fixed", "course"], both.Candidates.Select(t => t.Name));
        var auto = await tools.OpenAsync(new ToolDiscoveryRequest { Scope = _scope, Policy = Automatic with { Limit = 1 }, Description = "", Question = "课程" }, default);
        Assert.Equal("course", Assert.Single(auto.Candidates).Name);
        Assert.Empty((await tools.OpenAsync(new ToolDiscoveryRequest { Scope = _scope, Policy = Automatic, Description = "", Question = "天气" }, default)).Candidates);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => both.InvokeAsync(new ToolInvocationRequest { Name = "write" }, default));
    }

    /// <summary>授权撤销和别名冲突均不得继续派发。</summary>
    /// <returns>授权状态变化测试任务。</returns>
    [Fact]
    public async Task RevocationAndAliasConflictsFailClosed()
    {
        var access = new Access();
        var tool = new Local(Define(new ToolInvocationRequest { Name = "a" }));
        var tools = new ToolDiscoveryAppService([tool], access);
        var session = await tools.OpenAsync(new ToolDiscoveryRequest { Scope = _scope, Policy = Automatic, Description = "课程", Question = "" }, default);
        access.Allowed = false;
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => session.InvokeAsync(new ToolInvocationRequest { Name = "a" }, default));
        Assert.Empty((await tools.OpenAsync(new ToolDiscoveryRequest { Scope = _scope, Policy = Automatic, Description = "课程", Question = "" }, default)).Candidates);
        Assert.Equal(0, tool.Count);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new ToolDiscoveryAppService([tool, tool], new Access()).OpenAsync(new ToolDiscoveryRequest { Scope = _scope, Policy = Automatic, Description = "课程", Question = "" }, default));
    }

    /// <summary>未知、超限、重复及带参数的工具请求都不会产生额外调用。</summary>
    /// <param name="name">模拟模型请求的别名。</param>
    /// <param name="limit">允许调用次数。</param>
    /// <param name="withArgs">是否模拟未声明的用户标识参数。</param>
    /// <param name="count">预期真正执行的次数。</param>
    /// <returns>执行限制测试任务。</returns>
    [Theory]
    [InlineData("unknown", 4, false, 0)]
    [InlineData("a", 0, false, 0)]
    [InlineData("a", 4, true, 0)]
    [InlineData("a", 4, false, 1)]
    public async Task RejectInvalidCalls(string name, int limit, bool withArgs, int count)
    {
        var tool = new Local(Define(new ToolInvocationRequest { Name = "a" }));
        using var chat = new Model((_, _) => new FunctionCallContent("call", name,
            withArgs ? new Dictionary<string, object?> { ["userId"] = "other" } : []));
        var runner = new AgentRunAppService(new ChatModelGateway(chat, _meter), new ToolDiscoveryAppService([tool], new Access()));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            runner.RunAsync(new AgentRunRequest
            {
                Scope = _scope,
                Node = _node,
                Policy = Automatic,
                Description = "课程",
                Question = "查询",
                MaxCalls = limit
            }, default));
        Assert.Equal(count, tool.Count);
        if (withArgs) Assert.False(Assert.Single(_meter.Counts).Success);
    }

    /// <summary>验证多个工具顺序派发，已用工具从候选移除，取消后不再进入模型或工具。</summary>
    /// <returns>多轮调用与取消测试任务。</returns>
    [Fact]
    public async Task MultipleToolsAndCancellation()
    {
        var first = new Local(Define(new ToolInvocationRequest { Name = "a" }));
        var second = new Local(Define(new ToolInvocationRequest { Name = "b" }));
        var turns = 0;
        using var chat = new Model((_, options) =>
        {
            turns++;
            if (options.Tools is null) return new Microsoft.Extensions.AI.TextContent("汇总完成");
            return new FunctionCallContent($"call-{turns}", options.Tools[0].Name,
                new Dictionary<string, object?>());
        });
        var runner = new AgentRunAppService(new ChatModelGateway(chat, _meter), new ToolDiscoveryAppService([second, first], new Access()));
        var result = await runner.RunAsync(new AgentRunRequest { Scope = _scope, Node = _node, Policy = Automatic, Description = "课程", Question = "汇总" }, default);
        Assert.Equal(["a", "b"], result.Calls.Select(c => c.Name));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            runner.RunAsync(new AgentRunRequest { Scope = _scope, Node = _node, Policy = Automatic, Description = "课程", Question = "汇总" }, new CancellationToken(true)));
        Assert.Equal(3, turns);
        Assert.Equal(3, _meter.Calls.Select(x => x.CallId).Distinct().Count());
        Assert.All(_meter.Counts, usage =>
        {
            Assert.True(usage.Success);
            Assert.Equal(13, usage.Input);
            Assert.Equal(7, usage.Output);
            Assert.Equal(20, usage.Total);
        });
        Assert.All(_meter.Calls, call => Assert.Equal(_node, call.Node));
        Assert.Equal(1, first.Count);
        Assert.Equal(1, second.Count);
    }

    /// <summary>用内存管道连接真实 MCP 服务与客户端，验证声明、调用、结果回传和修订校验。</summary>
    /// <returns>完整的两轮模型决策测试任务。</returns>
    [Fact]
    public async Task McpToolRoundTrip()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var cancellationToken = timeout.Token;
        var input = new Pipe();
        var output = new Pipe();
        var count = 0;
        var remote = McpServerTool.Create(() => { count++; return "数学"; },
            new McpServerToolCreateOptions { Name = "courses" });
        await using var server = McpServer.Create(
            new StreamServerTransport(input.Reader.AsStream(), output.Writer.AsStream()),
            new McpServerOptions { ToolCollection = [remote] });
        var run = server.RunAsync(cancellationToken);
        try
        {
            await using var client = await McpClient.CreateAsync(
                new StreamClientTransport(input.Writer.AsStream(), output.Reader.AsStream()), cancellationToken: cancellationToken);
            var target = Assert.Single(await client.ListToolsAsync(cancellationToken: cancellationToken));
            var access = new Access();
            var binding = new McpReadTool(new McpBindingOptions
            {
                Definition = Define(new ToolInvocationRequest { Name = "my_courses" }),
                Scope = _scope,
                RemoteName = "courses",
                ApprovedSchema = target.JsonSchema.GetRawText()
            }, client, access);
            using var chat = new Model((messages, options) =>
            {
                if (messages.Count == 2)
                {
                    Assert.Equal("my_courses", Assert.Single(options.Tools!).Name);
                    return new FunctionCallContent("call-1", "my_courses", new Dictionary<string, object?>());
                }
                var reply = Assert.IsType<FunctionResultContent>(Assert.Single(messages.Last().Contents));
                Assert.Equal("数学", reply.Result);
                Assert.Null(options.Tools);
                return new Microsoft.Extensions.AI.TextContent("已找到数学课");
            });
            var runner = new AgentRunAppService(new ChatModelGateway(chat, _meter), new ToolDiscoveryAppService([binding], access));
            var result = await runner.RunAsync(new AgentRunRequest { Scope = _scope, Node = _node, Policy = Automatic, Description = "课程助手", Question = "我选了什么？" }, cancellationToken);
            Assert.Equal("已找到数学课", result.Answer);
            Assert.Equal("v1", Assert.Single(result.Calls).Revision);
            var drift = new McpReadTool(new McpBindingOptions
            {
                Definition = Define(new ToolInvocationRequest { Name = "my_courses" }),
                Scope = _scope,
                RemoteName = "courses",
                ApprovedSchema = "{}"
            }, client, access);
            await Assert.ThrowsAsync<InvalidOperationException>(() => drift.InvokeAsync(_scope, cancellationToken));
            access.Allowed = false;
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => binding.InvokeAsync(_scope, cancellationToken));
            Assert.Equal(1, count);
        }
        finally
        {
            await timeout.CancelAsync();
            try { await run; } catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
        }
    }

    /// <summary>模拟授权服务实时撤权。</summary>
    private sealed class Access : IToolAccess
    {
        /// <summary>本次检查的授权状态。</summary>
        public bool Allowed { get; set; } = true;

        /// <summary>返回测试预设的工具授权结果。</summary>
        /// <param name="request">待验证的工具访问请求。</param>
        /// <param name="cancellationToken">请求取消信号。</param>
        /// <returns>测试配置的允许状态。</returns>
        public Task<bool> AllowsAsync(ToolAccessRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(Allowed);
    }

    /// <summary>记录工具执行次数的本地替身。</summary>
    private sealed class Local : IReadTool
    {
        /// <summary>受测工具版本。</summary>
        private readonly ToolDefinition _definition;

        /// <summary>初始化Local。</summary>
        /// <param name="definition">受测工具版本。</param>
        public Local(ToolDefinition definition)
        {
            _definition = definition;
        }

        /// <summary>测试替身向会话公开的工具定义。</summary>
        public ToolDefinition Definition => _definition;

        /// <summary>实际进入工具的次数。</summary>
        public int Count { get; private set; }

        /// <summary>累计工具执行次数并返回固定的成功文本。</summary>
        /// <param name="scope">本次测试调用的执行范围。</param>
        /// <param name="cancellationToken">请求取消信号。</param>
        /// <returns>包含固定成功文本的任务。</returns>
        public Task<string> InvokeAsync(ExecutionScope scope, CancellationToken cancellationToken)
        {
            Count++;
            return Task.FromResult("ok");
        }
    }

    /// <summary>按测试指定的决策返回模型内容，无需连接真实模型。</summary>
    private sealed class Model : IChatClient
    {
        /// <summary>接收消息与选项并生成回复的函数。</summary>
        private readonly Func<List<ChatMessage>, ChatOptions, AIContent> _respond;

        /// <summary>初始化Model。</summary>
        /// <param name="respond">接收消息与选项并生成回复的函数。</param>
        public Model(Func<List<ChatMessage>, ChatOptions, AIContent> respond)
        {
            _respond = respond;
        }

        /// <summary>生成测试预设的非流式模型响应。</summary>
        /// <param name="messages">本轮测试对话消息。</param>
        /// <param name="options">可选的模型调用配置。</param>
        /// <param name="cancellationToken">请求取消信号。</param>
        /// <returns>模拟的模型响应。</returns>
        public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant, [_respond(messages.ToList(), options!)]))
            {
                Usage = new UsageDetails { InputTokenCount = 13, OutputTokenCount = 7, TotalTokenCount = 20 }
            });

        /// <summary>拒绝测试替身不支持的流式模型调用。</summary>
        /// <param name="messages">本轮测试对话消息。</param>
        /// <param name="options">可选的模型调用配置。</param>
        /// <param name="cancellationToken">请求取消信号。</param>
        /// <returns>此替身不生成流式响应。</returns>
        /// <exception cref="NotSupportedException">调用流式接口时始终抛出。</exception>
        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
            ChatOptions? options = null, CancellationToken cancellationToken = default) => throw new NotSupportedException();

        /// <summary>查询测试客户端的扩展服务。</summary>
        /// <param name="serviceType">请求的服务类型。</param>
        /// <param name="serviceKey">可选的服务键。</param>
        /// <returns>测试客户端未注册扩展服务，始终返回空。</returns>
        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        /// <summary>结束测试客户端的生命周期，无外部连接需要释放。</summary>
        public void Dispose() { }
    }
}
