using Tools.Application.Contracts.Access;
using Tools.Application.Contracts.Bindings;
using Tools.Application.Contracts.Definitions;
using Tools.Application.Contracts.Requests;
using Tools.Application.Contracts.Scopes;
using Tools.Mcp.Options;
using System.Text.Json;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace Tools.Mcp.Bindings;

/// <summary>调用已登记的无参 MCP 工具，连接由宿主按执行身份隔离并负责释放。</summary>
public sealed class McpReadTool : IReadTool
{
    /// <summary>审核通过的工具版本。</summary>
    private readonly ToolDefinition _definition;
    /// <summary>客户端绑定的执行身份。</summary>
    private readonly ExecutionScope _scope;
    /// <summary>已完成服务认证的专用连接。</summary>
    private readonly McpClient _client;
    /// <summary>服务端登记的远端名称，不接受模型指定。</summary>
    private readonly string _remoteName;
    /// <summary>审核时保存的输入结构原文。</summary>
    private readonly string _approvedSchema;
    /// <summary>在远端发现完成后、实际调用前再次核对授权。</summary>
    private readonly IToolAccess _access;

    /// <summary>初始化McpReadTool。</summary>
    /// <param name="binding">授权的工具绑定配置。</param>
    /// <param name="client">专属连接。</param>
    /// <param name="access">实时权限。</param>
    public McpReadTool(McpBindingOptions binding, McpClient client, IToolAccess access)
    {
        _definition = binding.Definition;
        _scope = binding.Scope;
        _remoteName = binding.RemoteName;
        _approvedSchema = binding.ApprovedSchema;
        _client = client;
        _access = access;
    }

    /// <summary>当前 MCP 绑定对应的只读工具定义。</summary>
    public ToolDefinition Definition => _definition;

    /// <summary>复核执行范围与远端工具声明后调用已批准的只读工具。</summary>
    /// <param name="current">本轮调用的执行范围。</param>
    /// <param name="cancellationToken">请求取消信号。</param>
    /// <returns>远端工具返回的文本。</returns>
    /// <exception cref="UnauthorizedAccessException">执行范围不匹配或工具未获只读批准。</exception>
    public async Task<string> InvokeAsync(ExecutionScope current, CancellationToken cancellationToken)
    {
        if (current != _scope || current.WorkspaceId != _definition.WorkspaceId || !_definition.ApprovedReadOnly)
            throw new UnauthorizedAccessException();

        var tools = await _client.ListToolsAsync(cancellationToken: cancellationToken);
        var target = tools.SingleOrDefault(t => t.Name == _remoteName);
        if (target is null || target.JsonSchema.GetRawText() != _approvedSchema || !IsParameterless(target.JsonSchema))
            throw new InvalidOperationException("远端工具不存在或输入结构已变更。");

        if (!await _access.AllowsAsync(new ToolAccessRequest { Scope = current, Tool = _definition }, cancellationToken))
            throw new UnauthorizedAccessException("MCP 调用权限已撤销。");
        var result = await _client.CallToolAsync(_remoteName, cancellationToken: cancellationToken);
        if (result.IsError == true || result.Content.Count != 1 || result.Content[0] is not TextContentBlock text)
            throw new InvalidOperationException("只接受单段成功的 MCP 文本响应。");
        return text.Text;
    }

    /// <summary>只允许简单空对象声明，包含参数、引用或组合结构的工具留待后续支持。</summary>
    /// <param name="schema">来自 MCP 服务的输入结构。</param>
    /// <returns>能否以空参数对象安全匹配当前适配器。</returns>
    private static bool IsParameterless(JsonElement schema) =>
        schema.ValueKind == JsonValueKind.Object &&
        schema.TryGetProperty("type", out var type) && type.ValueEquals("object") &&
        schema.EnumerateObject().All(field => field.Name switch
        {
            "type" or "title" or "description" or "$schema" => true,
            "properties" => field.Value.ValueKind == JsonValueKind.Object && !field.Value.EnumerateObject().Any(),
            "required" => field.Value.ValueKind == JsonValueKind.Array && field.Value.GetArrayLength() == 0,
            "additionalProperties" => field.Value.ValueKind == JsonValueKind.False,
            _ => false
        });
}
