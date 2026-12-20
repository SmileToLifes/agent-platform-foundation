using Agents.Application.Contracts.Access;
using Agents.Application.Contracts.Scopes;
using System.Security.Claims;

namespace AgentPlatform.Agent.Api.Access;

/// <summary>从同一已认证身份解析 agents.read.own 权限及其工作空间。</summary>
internal sealed class AgentReadAccess : IAgentReadAccess
{
    /// <summary>提供已认证请求主体的 HTTP 上下文访问器。</summary>
    private readonly IHttpContextAccessor _accessor;

    /// <summary>初始化AgentReadAccess。</summary>
    /// <param name="accessor">提供已认证请求主体的 HTTP 上下文访问器。</param>
    public AgentReadAccess(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    /// <summary>当前主体获准读取的范围，无法确认身份或权限时为空。</summary>
    public AgentReadScope? Current
    {
        get
        {
            // 只信任认证中间件写入同一身份的授权信息，禁止从请求头推断工作空间。
            if (_accessor.HttpContext?.User.Identity is not ClaimsIdentity { IsAuthenticated: true } identity ||
                !identity.HasClaim("permission", "agents.read.own") ||
                !Guid.TryParse(identity.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var ownerId) ||
                !Guid.TryParse(identity.FindFirst("workspace_id")?.Value, out var workspaceId))
                return null;

            return new AgentReadScope { WorkspaceId = workspaceId, OwnerId = ownerId };
        }
    }
}
