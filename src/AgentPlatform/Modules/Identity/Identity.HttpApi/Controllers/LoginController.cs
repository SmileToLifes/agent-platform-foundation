using Microsoft.Extensions.DependencyInjection;
using System.Security.Claims;
using System.Security.Cryptography;
using Identity.Application.Contracts.Gateways;
using Identity.Application.Contracts.IServices;
using Identity.Application.Contracts.Options;
using Identity.Application.Contracts.Requests;
using Identity.Application.Contracts.Sessions;
using BuildingBlocks.AspNetCore.Controllers;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace Identity.HttpApi.Controllers;

/// <summary>人员登录及主动绑定入口，所有表单操作都验证防伪令牌。</summary>
[Route("api/v1/auth")]
[AutoValidateAntiforgeryToken]
[EnableRateLimiting("login")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class LoginController : ApiControllerBase
{
    /// <summary>认证用例。</summary>
    private readonly IIdentityAppService _service;
    /// <summary>外部凭据验证。</summary>
    private readonly ILoginGateway _gateway;
    /// <summary>可用认证方式。</summary>
    private readonly PlatformLoginOptions _options;
    /// <summary>限定用途及有效期的 CAS 状态保护器。</summary>
    private readonly ITimeLimitedDataProtector _state;

    /// <summary>绑定当前部署的认证服务。</summary>
    /// <param name="service">身份服务。</param>
    /// <param name="gateway">外部适配器。</param>
    /// <param name="options">部署选项。</param>
    /// <param name="protection">回调保护。</param>
    public LoginController(IIdentityAppService service, ILoginGateway gateway,
        IOptions<PlatformLoginOptions> options, IDataProtectionProvider protection)
    {
        _service = service;
        _gateway = gateway;
        _options = options.Value;
        _state = protection.CreateProtector("Identity.Cas.Callback.v1").ToTimeLimitedDataProtector();
    }

    /// <summary>公开查询已启用的登录入口和本次操作的防伪令牌，不公开连接信息。</summary>
    /// <returns>登录能力与请求令牌。</returns>
    [HttpGet("methods")]
    public IActionResult Methods() => Ok(Success(new
    {
        Local = _options.EnableLocal, Register = _options.AllowRegistration,
        Cas = _options.CasServer != null, Oidc = _options.OidcAuthority != null, Ldap = _options.LdapHost != null,
        Token = HttpContext.RequestServices.GetRequiredService<IAntiforgery>().GetAndStoreTokens(HttpContext).RequestToken
    }));

    /// <summary>查询本人的平台身份和个人空间，未登录返回 401。</summary>
    /// <returns>当前用户与空间标识。</returns>
    [HttpGet("me")]
    public IActionResult Me() => User.Identity?.IsAuthenticated == true
        ? Ok(Success(new { UserId = User.FindFirstValue(ClaimTypes.NameIdentifier), WorkspaceId = User.FindFirstValue("workspace_id") }))
        : Unauthorized();

    /// <summary>本地注册、密码登录、目录登录或绑定，未启用或凭据无效时拒绝。</summary>
    /// <param name="operation">受支持的操作。</param>
    /// <param name="credentials">账号和密码。</param>
    /// <param name="cancellationToken">取消信号。</param>
    /// <returns>登录后的个人空间。</returns>
    [HttpPost("password/{operation}")]
    public async Task<IActionResult> PasswordAsync([FromRoute] string operation, [FromBody] PasswordRequest credentials,
        CancellationToken cancellationToken)
    {
        if (!Request.IsHttps) return BadRequest();
        if (operation is "local" or "register" && _options.EnableLocal &&
            (operation != "register" || _options.AllowRegistration))
            return await IssueAsync(await _service.AuthenticateAsync(new SignInRequest
            {
                ProviderCode = "local", ExternalId = credentials.Username, Password = credentials.Password,
                IsRegistration = operation == "register"
            }, cancellationToken), cancellationToken);
        if (operation is not ("ldap" or "link-ldap") || _options.LdapHost == null) return NotFound();
        var link = operation == "link-ldap" ? await RecentUserAsync(cancellationToken) : null;
        if (operation == "link-ldap" && link == null) return Unauthorized();
        return await IssueAsync(await _gateway.VerifyAsync(new DirectoryRequest
        {
            Credentials = credentials, LinkUserId = link
        }, cancellationToken), cancellationToken);
    }

    /// <summary>发起单点登录，主动绑定需要最近五分钟内登录。未知方式返回 404。</summary>
    /// <param name="provider">cas 或 oidc。</param>
    /// <param name="link">是否绑定到当前用户。</param>
    /// <param name="cancellationToken">请求取消信号。</param>
    /// <returns>身份源重定向。</returns>
    [HttpPost("start/{provider}")]
    public async Task<IActionResult> StartAsync([FromRoute] string provider, [FromQuery] bool link, CancellationToken cancellationToken)
    {
        if (!Request.IsHttps) return BadRequest();
        var actor = link ? await RecentUserAsync(cancellationToken) : null;
        if (link && actor == null) return Unauthorized();
        if (provider == "oidc" && _options.OidcAuthority != null)
        {
            var properties = new AuthenticationProperties { RedirectUri = "/api/v1/auth/me" };
            if (link) properties.Items["link"] = actor.ToString();
            return Challenge(properties, "oidc");
        }
        if (provider != "cas" || _options.CasServer == null) return NotFound();
        var nonce = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        Response.Cookies.Append("__Host-cas", _state.Protect(nonce + ":" + actor, TimeSpan.FromMinutes(5)),
            new CookieOptions { Secure = true, HttpOnly = true, Path = "/", SameSite = SameSiteMode.Lax });
        var service = _options.PublicOrigin + "/api/v1/auth/cas?state=" + nonce;
        return Redirect(_options.CasServer.TrimEnd('/') + "/login?service=" + Uri.EscapeDataString(service)
            + (link ? "&renew=true" : ""));
    }

    /// <summary>CAS 票据回调，拒绝缺失、过期或与发起浏览器不一致的状态。</summary>
    /// <param name="state">登录关联值。</param>
    /// <param name="ticket">临时票据。</param>
    /// <param name="cancellationToken">取消信号。</param>
    /// <returns>已验证的个人空间或拒绝结果。</returns>
    [HttpGet("cas")]
    public async Task<IActionResult> CasAsync([FromQuery] string state, [FromQuery] string ticket,
        CancellationToken cancellationToken)
    {
        if (!Request.IsHttps || _options.CasServer == null || Request.Cookies["__Host-cas"] is not string cookie)
            return Unauthorized();
        string[] parts;
        try { parts = _state.Unprotect(cookie).Split(':'); }
        catch (CryptographicException) { return Unauthorized(); }
        if (parts.Length != 2 || parts[0] != state) return Unauthorized();
        Response.Cookies.Delete("__Host-cas", new CookieOptions { Secure = true, Path = "/" });
        var actor = parts[1].Length == 0 ? null : await RecentUserAsync(cancellationToken);
        if (parts[1] != actor.ToString()) return Unauthorized();
        return await IssueAsync(await _gateway.VerifyAsync(new CasRequest
        {
            Ticket = ticket, Service = _options.PublicOrigin + "/api/v1/auth/cas?state=" + state, LinkUserId = actor
        }, cancellationToken), cancellationToken);
    }

    /// <summary>退出本平台浏览器会话，重复操作安全。</summary>
    /// <param name="cancellationToken">请求取消信号。</param>
    /// <returns>退出结果。</returns>
    [HttpPost("logout")]
    public async Task<IActionResult> LogoutAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await HttpContext.SignOutAsync();
        return Ok(Success(true));
    }

    /// <summary>绑定前复核当前平台身份及签发时间。</summary>
    /// <param name="cancellationToken">请求取消信号。</param>
    /// <returns>近期登录用户，否则为空。</returns>
    private async Task<Guid?> RecentUserAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var result = await HttpContext.AuthenticateAsync();
        return result.Properties?.IssuedUtc >= DateTimeOffset.UtcNow.AddMinutes(-5) &&
            Guid.TryParse(result.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var user) ? user : null;
    }

    /// <summary>仅接受平台认证成功结果，失败时不区分账号是否存在。</summary>
    /// <param name="session">已核实的个人空间会话。</param>
    /// <param name="cancellationToken">请求取消信号。</param>
    /// <returns>受保护的登录结果。</returns>
    private async Task<IActionResult> IssueAsync(PersonalSession? session, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (session == null) return Unauthorized();
        await HttpContext.SignInAsync(new ClaimsPrincipal(new ClaimsIdentity([
            new Claim(ClaimTypes.NameIdentifier, session.UserId.ToString()),
            new Claim("workspace_id", session.WorkspaceId.ToString()),
            new Claim("permission", "agents.read.own")], "Cookies")));
        return Ok(Success(session));
    }
}
