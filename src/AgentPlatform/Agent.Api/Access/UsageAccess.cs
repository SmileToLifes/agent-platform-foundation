using ModelGateway.Application.Contracts.Access;
using System.Security.Claims;

namespace AgentPlatform.Agent.Api.Access;

/// <summary>只接受同一认证身份内的工作空间和用量管理权限。</summary>
internal sealed class UsageAccess : IUsageAccess
{
    /// <summary>当前请求的主体来源。</summary>
    private readonly IHttpContextAccessor _accessor;

    /// <summary>初始化UsageAccess。</summary>
    /// <param name="accessor">当前请求的主体来源。</param>
    public UsageAccess(IHttpContextAccessor accessor)
    {
        _accessor = accessor;
    }

    /// <summary>获准查看模型用量的工作空间标识，未授权时为空。</summary>
    public Guid? WorkspaceId => _accessor.HttpContext?.User.Identity is ClaimsIdentity { IsAuthenticated: true } identity &&
        identity.HasClaim("permission", "models.usage.read") &&
        Guid.TryParse(identity.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var actor) && actor != Guid.Empty &&
        Guid.TryParse(identity.FindFirst("workspace_id")?.Value, out var workspace) ? workspace : null;
}
