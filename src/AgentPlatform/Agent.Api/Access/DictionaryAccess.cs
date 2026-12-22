using Dictionaries.Application.Contracts.Access;
using Dictionaries.Application.Contracts.Scopes;
using System.Security.Claims;

namespace AgentPlatform.Agent.Api.Access;

/// <summary>只使用同一个已认证身份的主体、工作空间及字典权限。</summary>
internal sealed class DictionaryAccess : IDictionaryAccess
{
    /// <summary>当前请求的认证信息。</summary>
    private readonly IHttpContextAccessor _accessor;

    /// <summary>绑定请求访问器。</summary>
    /// <param name="accessor">当前请求。</param>
    public DictionaryAccess(IHttpContextAccessor accessor) => _accessor = accessor;

    /// <summary>当前身份的字典访问范围，缺少有效工作空间或读取权限时为空。</summary>
    public DictionaryScope? Current
    {
        get
        {
            if (_accessor.HttpContext?.User.Identity is not ClaimsIdentity { IsAuthenticated: true } identity ||
                !Guid.TryParse(identity.FindFirst("workspace_id")?.Value, out var workspace) || workspace == Guid.Empty ||
                !Guid.TryParse(identity.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var actor) || actor == Guid.Empty)
                return null;
            var manage = identity.HasClaim("permission", "dictionaries.manage");
            if (!manage && !identity.HasClaim("permission", "dictionaries.read")) return null;
            return new DictionaryScope { ActorId = actor, WorkspaceId = workspace, CanManage = manage };
        }
    }
}
