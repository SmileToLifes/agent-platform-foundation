using Tools.Application.Contracts.Access;
using Tools.Application.Contracts.Bindings;
using Tools.Application.Contracts.Definitions;
using Tools.Application.Contracts.Enums;
using Tools.Application.Contracts.IServices;
using Tools.Application.Contracts.Requests;
using Tools.Application.Contracts.Scopes;
using Tools.Application.Contracts.Sessions;
using System.Text.RegularExpressions;

namespace Tools.Application.Services;

/// <summary>在宿主登记的只读工具中先做权限过滤，再按匹配词条选取候选。</summary>
public sealed class ToolDiscoveryAppService : IToolDiscoveryAppService
{
    /// <summary>当前部署允许的工具绑定。</summary>
    private readonly IEnumerable<IReadTool> _bindings;
    /// <summary>查询实时授权的服务。</summary>
    private readonly IToolAccess _access;

    /// <summary>初始化 ToolDiscoveryAppService。</summary>
    /// <param name="bindings">当前部署允许的工具绑定。</param>
    /// <param name="access">查询实时授权的服务。</param>
    public ToolDiscoveryAppService(IEnumerable<IReadTool> bindings, IToolAccess access)
    {
        _bindings = bindings;
        _access = access;
    }

    /// <summary>根据执行范围、工具策略和访问权限创建工具会话。</summary>
    /// <param name="request">当前执行上下文和发现条件。</param>
    /// <param name="cancellationToken">请求取消信号。</param>
    /// <returns>限定候选工具范围的执行会话。</returns>
    public async Task<IToolSession> OpenAsync(ToolDiscoveryRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (request.Scope.WorkspaceId == Guid.Empty || request.Scope.ActorId == Guid.Empty ||
            request.Scope.VersionId == Guid.Empty || request.Scope.ExecutionId == Guid.Empty)
            throw new UnauthorizedAccessException();
        if (!Enum.IsDefined(request.Policy.Mode) || request.Policy.Limit is < 1 or > 32 ||
            request.Policy.Fixed.Count > request.Policy.Limit || request.Policy.Categories.IsDefault ||
            (request.Policy.Mode == ToolMode.Automatic && request.Policy.Fixed.Count != 0))
            throw new ArgumentException("无效的工具选择策略。", nameof(request.Policy));

        var candidates = new List<(IReadTool Binding, ToolDefinition Tool, int Score)>();
        foreach (var binding in _bindings)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var tool = binding.Definition;
            if (tool.WorkspaceId != request.Scope.WorkspaceId || !tool.ApprovedReadOnly ||
                string.IsNullOrWhiteSpace(tool.Revision) || !Regex.IsMatch(tool.Name, @"\A[a-zA-Z0-9_-]{1,64}\z"))
                continue;

            var pinned = request.Policy.Fixed.TryGetValue(tool.Name, out var revision);
            // 混合模式不能用同名的其他版本替代已固定的修订。
            if (pinned ? revision != tool.Revision :
                request.Policy.Mode == ToolMode.Manual || !request.Policy.Categories.Contains(tool.Category))
                continue;
            if (!await _access.AllowsAsync(new ToolAccessRequest { Scope = request.Scope, Tool = tool }, cancellationToken)) continue;

            var score = pinned ? int.MaxValue : tool.Keywords
                .Where(word => !string.IsNullOrWhiteSpace(word))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Sum(word => (request.Description.Contains(word, StringComparison.OrdinalIgnoreCase) ? 1 : 0)
                    + (request.Question.Contains(word, StringComparison.OrdinalIgnoreCase) ? 2 : 0));
            if (score > 0) candidates.Add((binding, tool, score));
        }

        if (candidates.Select(c => c.Tool.Name).Distinct(StringComparer.Ordinal).Count() != candidates.Count)
            throw new InvalidOperationException("候选工具别名冲突，请检查活动修订。");

        var selected = candidates.OrderByDescending(c => c.Score)
            .ThenBy(c => c.Tool.Name, StringComparer.Ordinal).Take(request.Policy.Limit)
            .ToDictionary(c => c.Tool.Name, c => (c.Binding, c.Tool), StringComparer.Ordinal);
        return new Session(new SessionContext { Scope = request.Scope, Selected = selected }, _access);
    }

    /// <summary>冻结的单次执行和工具绑定。</summary>
    private sealed class SessionContext
    {
        /// <summary>冻结的执行身份。</summary>
        public required ExecutionScope Scope { get; init; }

        /// <summary>按工具别名固定的授权修订。</summary>
        public required IReadOnlyDictionary<string, (IReadTool Binding, ToolDefinition Tool)> Selected { get; init; }
    }

    /// <summary>只持有本次已授权的候选，避免调用时重新按名称解析到其他版本。</summary>
    private sealed class Session : IToolSession
    {
        /// <summary>执行身份和固定的工具修订。</summary>
        private readonly SessionContext _context;
        /// <summary>实时授权服务。</summary>
        private readonly IToolAccess _access;

        /// <summary>创建冻结的工具会话。</summary>
        /// <param name="context">执行上下文。</param>
        /// <param name="access">实时授权服务。</param>
        public Session(SessionContext context, IToolAccess access)
        {
            _context = context;
            _access = access;
            Candidates = context.Selected.Values.Select(x => x.Tool).ToList().AsReadOnly();
        }

        /// <summary>当前会话可向模型声明的候选工具。</summary>
        public IReadOnlyList<ToolDefinition> Candidates { get; }

        /// <summary>校验工具别名和执行权限后调用会话中的候选工具。</summary>
        /// <param name="request">模型请求的工具及调用上下文。</param>
        /// <param name="cancellationToken">请求取消信号。</param>
        /// <returns>工具执行返回的文本。</returns>
        public async Task<string> InvokeAsync(ToolInvocationRequest request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!_context.Selected.TryGetValue(request.Name, out var item) || item.Binding.Definition != item.Tool ||
                !await _access.AllowsAsync(new ToolAccessRequest { Scope = _context.Scope, Tool = item.Tool }, cancellationToken))
                throw new UnauthorizedAccessException("工具不可用或授权已变更。");
            return await item.Binding.InvokeAsync(_context.Scope, cancellationToken);
        }
    }
}
