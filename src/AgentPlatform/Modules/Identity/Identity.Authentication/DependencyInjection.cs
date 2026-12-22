using System.Security.Claims;
using System.Text.RegularExpressions;
using Identity.Application.Contracts.Gateways;
using Identity.Application.Contracts.IServices;
using Identity.Application.Contracts.Options;
using Identity.Application.Contracts.Requests;
using Identity.Application.Contracts.Sessions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Identity.Authentication;

/// <summary>装配登录方式和短期个人会话。</summary>
public static class DependencyInjection
{
    /// <summary>验证可信端点后注册认证处理器。</summary>
    /// <param name="services">服务集合。</param>
    /// <param name="configuration">宿主配置。</param>
    /// <returns>装配结果。</returns>
    public static IServiceCollection AddPlatformLogin(this IServiceCollection services, IConfiguration configuration)
    {
        var settings = new PlatformLoginOptions();
        configuration.GetSection("PlatformLogin").Bind(settings);
        if (!Valid(settings)) throw new InvalidOperationException("PlatformLogin 配置不完整或端点不可信");
        services.AddSingleton<IOptions<PlatformLoginOptions>>(Options.Create(settings));
        services.AddHttpClient<ILoginGateway, LoginGateway>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(8);
            client.MaxResponseContentBufferSize = 65536;
        }).RemoveAllLoggers().ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
        {
            AllowAutoRedirect = false, UseCookies = false, ConnectTimeout = TimeSpan.FromSeconds(3)
        });

        var auth = services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(cookie =>
        {
            cookie.Cookie.Name = "__Host-platform";
            cookie.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            cookie.Cookie.SameSite = SameSiteMode.Lax;
            cookie.Cookie.HttpOnly = true;
            cookie.ExpireTimeSpan = TimeSpan.FromMinutes(20);
            cookie.SlidingExpiration = false;
            cookie.Events.OnValidatePrincipal = async context =>
            {
                var principal = context.Principal!;
                var service = context.HttpContext.RequestServices.GetRequiredService<IIdentityAppService>();
                if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var user) ||
                    !Guid.TryParse(principal.FindFirstValue("workspace_id"), out var space) ||
                    !await service.IsActiveAsync(new PersonalSession { UserId = user, WorkspaceId = space },
                        context.HttpContext.RequestAborted)) context.RejectPrincipal();
            };
        });

        if (settings.OidcAuthority != null)
            auth.AddOpenIdConnect("oidc", oidc =>
            {
                oidc.Authority = settings.OidcAuthority;
                oidc.ClientId = settings.OidcClientId;
                oidc.ClientSecret = settings.OidcClientSecret;
                oidc.ResponseType = "code";
                oidc.ResponseMode = "query";
                oidc.UsePkce = true;
                oidc.MapInboundClaims = false;
                oidc.BackchannelTimeout = TimeSpan.FromSeconds(10);
                oidc.RemoteAuthenticationTimeout = TimeSpan.FromMinutes(5);
                oidc.Events.OnRedirectToIdentityProvider = context =>
                {
                    context.ProtocolMessage.RedirectUri = settings.PublicOrigin + "/signin-oidc";
                    if (context.Properties.Items.ContainsKey("link")) context.ProtocolMessage.Prompt = "login";
                    return Task.CompletedTask;
                };
                oidc.Events.OnRemoteFailure = context =>
                {
                    context.HandleResponse();
                    context.Response.StatusCode = 401;
                    return Task.CompletedTask;
                };
                oidc.Events.OnTicketReceived = async context =>
                {
                    var subject = context.Principal?.FindFirstValue("sub");
                    var current = await context.HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                    context.Properties!.Items.TryGetValue("link", out var link);
                    if (subject == null || (link != null && current.Principal?.FindFirstValue(ClaimTypes.NameIdentifier) != link))
                    {
                        context.HandleResponse();
                        context.Response.StatusCode = 401;
                        return;
                    }
                    var service = context.HttpContext.RequestServices.GetRequiredService<IIdentityAppService>();
                    var session = await service.AuthenticateAsync(new SignInRequest
                    {
                        ProviderCode = "oidc:" + settings.OidcAuthority, ExternalId = subject,
                        IsRegistration = false, LinkUserId = link == null ? null : Guid.Parse(link)
                    }, context.HttpContext.RequestAborted);
                    if (session == null)
                    {
                        context.HandleResponse();
                        context.Response.StatusCode = 403;
                        return;
                    }
                    // 清除外部角色及权限，只签发平台个人空间权限。
                    context.Principal = new ClaimsPrincipal(new ClaimsIdentity([
                        new Claim(ClaimTypes.NameIdentifier, session.UserId.ToString()),
                        new Claim("workspace_id", session.WorkspaceId.ToString()),
                        new Claim("permission", "agents.read.own")], "Cookies"));
                    context.Properties.Items.Clear();
                };
            });
        return services;
    }

    /// <summary>所有回调绑定固定 HTTPS 源，目录服务只接受完整的域配置。</summary>
    /// <param name="settings">登录配置。</param>
    /// <returns>可安全注册时为真。</returns>
    private static bool Valid(PlatformLoginOptions settings)
    {
        foreach (var endpoint in new[] { settings.PublicOrigin, settings.CasServer, settings.OidcAuthority })
            if (endpoint != null && (endpoint.Length > 240 || !Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) ||
                uri.Scheme != "https" || uri.UserInfo + uri.Query + uri.Fragment != "")) return false;
        if ((settings.OidcAuthority != null || settings.CasServer != null) &&
            (settings.PublicOrigin == null || new Uri(settings.PublicOrigin).GetLeftPart(UriPartial.Authority) != settings.PublicOrigin)) return false;
        if (settings.OidcAuthority != null && (string.IsNullOrWhiteSpace(settings.OidcClientId) ||
            string.IsNullOrWhiteSpace(settings.OidcClientSecret))) return false;
        if (settings.AllowRegistration && !settings.EnableLocal) return false;
        return settings.LdapHost == null || (Uri.CheckHostName(settings.LdapHost) == UriHostNameType.Dns &&
            settings.LdapDomain != null && Regex.IsMatch(settings.LdapDomain, @"\A[a-zA-Z0-9.-]{1,200}\z") &&
            !string.IsNullOrWhiteSpace(settings.LdapBase));
    }
}
