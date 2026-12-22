using System.Net;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.AspNetCore.WebUtilities;
using System.Net.Http.Json;
using System.Text.Json;
using Identity.Application.Contracts.IServices;
using Identity.Application.Contracts.Requests;
using Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

/// <summary>身份认证与绑定隔离测试。</summary>
public sealed partial class AgentsTests
{
    /// <summary>模拟 OIDC 元数据，验证回调与 PKCE，拒绝非法目录短账号。</summary>
    /// <returns>不访问外部服务的登录协议测试。</returns>
    [Fact]
    public async Task ExternalLoginUsesFixedOriginAndRejectsInvalidDirectoryNames()
    {
        await using var host = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("PlatformLogin:OidcAuthority", "https://id.example.test");
            builder.UseSetting("PlatformLogin:PublicOrigin", "https://portal.example.test");
            builder.UseSetting("PlatformLogin:OidcClientId", "portal");
            builder.UseSetting("PlatformLogin:OidcClientSecret", Guid.NewGuid().ToString());
            builder.UseSetting("PlatformLogin:LdapHost", "ad.example.test");
            builder.UseSetting("PlatformLogin:LdapDomain", "example.test");
            builder.UseSetting("PlatformLogin:LdapBase", "DC=example,DC=test");
            builder.ConfigureServices(services => services.Configure<OpenIdConnectOptions>("oidc", options =>
                options.Configuration = new OpenIdConnectConfiguration
                {
                    Issuer = "https://id.example.test",
                    AuthorizationEndpoint = "https://id.example.test/authorize"
                }));
        });
        using var client = host.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false
        });
        var methods = await client.GetFromJsonAsync<JsonElement>("/api/v1/auth/methods");
        client.DefaultRequestHeaders.Add("RequestVerificationToken",
            methods.GetProperty("data").GetProperty("token").GetString());
        var challenge = await client.PostAsync("/api/v1/auth/start/oidc", null);
        Assert.Equal(HttpStatusCode.Redirect, challenge.StatusCode);
        var query = QueryHelpers.ParseQuery(challenge.Headers.Location!.Query);
        Assert.Equal("https://portal.example.test/signin-oidc", query["redirect_uri"].ToString());
        Assert.Equal("S256", query["code_challenge_method"].ToString());
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.PostAsync("/api/v1/auth/start/oidc?link=true", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync("/api/v1/auth/password/ldap",
            new { username = "invalid name", password = Guid.NewGuid().ToString() })).StatusCode);
    }

    /// <summary>模拟校方验证，测试中禁止访问实际登录站点。</summary>
    private sealed class CasValidationHandler : HttpMessageHandler
    {
        /// <summary>核对模拟 CAS 验证请求并返回包含测试用户标识的成功响应。</summary>
        /// <param name="request">发往模拟票据验证服务的请求。</param>
        /// <param name="cancellationToken">请求取消信号。</param>
        /// <returns>模拟的 CAS XML 响应。</returns>
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal("/cas/serviceValidate", request.RequestUri!.AbsolutePath);
            Assert.Equal("example", QueryHelpers.ParseQuery(request.RequestUri.Query)["ticket"].ToString());
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent($"""
                    <cas:serviceResponse xmlns:cas="http://www.yale.edu/tp/cas">
                    <cas:authenticationSuccess><cas:user>{Guid.NewGuid()}</cas:user></cas:authenticationSuccess>
                    </cas:serviceResponse>
                    """)
            });
        }
    }

    /// <summary>验证默认关闭以及未授权浏览器无法读取会话。</summary>
    /// <returns>登录入口探测任务。</returns>
    [Fact]
    public async Task AnonymousSessionIsDenied()
    {
        await using var host = new WebApplicationFactory<Program>();
        using var client = host.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/v1/auth/me")).StatusCode);
        var methods = await client.GetFromJsonAsync<JsonElement>("/api/v1/auth/methods");
        Assert.False(methods.GetProperty("data").GetProperty("local").GetBoolean());
    }

    /// <summary>测试两种 HTTP 模式下迁移、密码登录、绑定保护、会话失效和审计。</summary>
    /// <returns>隔离数据库验证任务。</returns>
    [PostgresFact]
    public async Task PersonalLoginAndBindingsStayIsolated()
    {
        foreach (var mode in new[] { "Rest", "GetPostOnly" })
        {
            await using var host = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            {
                builder.UseSetting("Api:HttpMethodMode", mode);
                builder.ConfigureServices(services => services.AddHttpClient("ILoginGateway")
                    .ConfigurePrimaryHttpMessageHandler(() => new CasValidationHandler()));
                builder.UseSetting("PlatformLogin:EnableLocal", "true");
                builder.UseSetting("PlatformLogin:AllowRegistration", "true");
                builder.UseSetting("PlatformLogin:CasServer", "https://login.example.test/cas");
                builder.UseSetting("PlatformLogin:PublicOrigin", "https://localhost");
                builder.UseSetting("ConnectionStrings:AgentPlatform", Environment.GetEnvironmentVariable("AGENTS_TEST_DATABASE"));
            });
            using var client = host.CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false
            });
            await using var scope = host.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
            Assert.Equal(Environment.GetEnvironmentVariable("AGENTS_TEST_DATABASE"), db.Database.GetConnectionString());
            await db.Database.MigrateAsync();
            Assert.False(db.Database.HasPendingModelChanges());
            var username = Guid.NewGuid().ToString("N");
            var credentials = new { username, password = Guid.NewGuid().ToString() };
            const string root = "/api/v1/auth/";
            Assert.Equal(HttpStatusCode.BadRequest,
                (await client.PostAsJsonAsync(root + "password/register", credentials)).StatusCode);
            var methods = await client.GetFromJsonAsync<JsonElement>(root + "methods");
            client.DefaultRequestHeaders.Add("RequestVerificationToken",
                methods.GetProperty("data").GetProperty("token").GetString());
            Assert.Equal(HttpStatusCode.Unauthorized,
                (await client.GetAsync(root + "cas?state=bad&ticket=unused")).StatusCode);
            var response = await client.PostAsJsonAsync(root + "password/register", credentials);
            response.EnsureSuccessStatusCode();
            var data = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data");
            var user = data.GetProperty("userId").GetGuid();
            var space = data.GetProperty("workspaceId").GetGuid();
            Assert.NotEqual(Guid.Empty, space);
            (await client.GetAsync(root + "me")).EnsureSuccessStatusCode();
            client.DefaultRequestHeaders.Remove("RequestVerificationToken");
            methods = await client.GetFromJsonAsync<JsonElement>(root + "methods");
            client.DefaultRequestHeaders.Add("RequestVerificationToken",
                methods.GetProperty("data").GetProperty("token").GetString());
            var challenge = await client.PostAsync(root + "start/cas?link=true", null);
            Assert.Equal(HttpStatusCode.Redirect, challenge.StatusCode);
            var callback = QueryHelpers.ParseQuery(challenge.Headers.Location!.Query)["service"].ToString();
            var verified = await client.GetAsync(callback + "&ticket=example");
            verified.EnsureSuccessStatusCode();
            Assert.Equal(user, (await verified.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("data").GetProperty("userId").GetGuid());
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(callback + "&ticket=example")).StatusCode);
            (await client.PostAsync(root + "logout", null)).EnsureSuccessStatusCode();
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(root + "me")).StatusCode);
            client.DefaultRequestHeaders.Remove("RequestVerificationToken");
            methods = await client.GetFromJsonAsync<JsonElement>(root + "methods");
            client.DefaultRequestHeaders.Add("RequestVerificationToken",
                methods.GetProperty("data").GetProperty("token").GetString());
            Assert.Equal(HttpStatusCode.Unauthorized,
                (await client.PostAsJsonAsync(root + "password/register", credentials)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsJsonAsync(root + "password/local",
                new { username, password = Guid.NewGuid().ToString() })).StatusCode);
            (await client.PostAsJsonAsync(root + "password/local", credentials)).EnsureSuccessStatusCode();

            var service = scope.ServiceProvider.GetRequiredService<IIdentityAppService>();
            var bound = await service.AuthenticateAsync(new SignInRequest
            {
                ExternalId = username, ProviderCode = "test", IsRegistration = false, LinkUserId = user
            }, CancellationToken.None);
            Assert.Equal(space, bound?.WorkspaceId);
            Assert.Null(await service.AuthenticateAsync(new SignInRequest
            {
                ExternalId = username, ProviderCode = "test", IsRegistration = false, LinkUserId = Guid.NewGuid()
            }, CancellationToken.None));
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE iam.user_account SET is_enabled=false WHERE id={user}");
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(root + "me")).StatusCode);
        }
    }
}
