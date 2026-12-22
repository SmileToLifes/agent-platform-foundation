using System.DirectoryServices.Protocols;
using System.Net;
using DirectoryRequest = Identity.Application.Contracts.Requests.DirectoryRequest;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using Identity.Application.Contracts.Gateways;
using Identity.Application.Contracts.IServices;
using Identity.Application.Contracts.Options;
using Identity.Application.Contracts.Requests;
using Identity.Application.Contracts.Sessions;
using Microsoft.Extensions.Options;

namespace Identity.Authentication;

/// <summary>调用固定 CAS 服务或通过 LDAPS 绑定 AD 并获取稳定对象标识。</summary>
internal sealed class LoginGateway : ILoginGateway
{
    /// <summary>不跟随重定向的票据验证客户端。</summary>
    private readonly HttpClient _client;
    /// <summary>部署绑定。</summary>
    private readonly PlatformLoginOptions _options;
    /// <summary>身份应用服务。</summary>
    private readonly IIdentityAppService _service;

    /// <summary>初始化外部验证。</summary>
    /// <param name="client">CAS 客户端。</param>
    /// <param name="options">可信服务配置。</param>
    /// <param name="service">登录与绑定用例。</param>
    public LoginGateway(HttpClient client, IOptions<PlatformLoginOptions> options, IIdentityAppService service)
    {
        _client = client;
        _options = options.Value;
        _service = service;
    }

    /// <summary>向配置的 CAS 服务验证票据，并使用返回的用户标识登录或绑定。</summary>
    /// <param name="request">票据、原始回调地址和可选绑定用户。</param>
    /// <param name="cancellationToken">请求取消信号。</param>
    /// <returns>验证通过后的个人会话，拒绝时为空。</returns>
    public async Task<PersonalSession?> VerifyAsync(CasRequest request, CancellationToken cancellationToken)
    {
        if (_options.CasServer is not string server || string.IsNullOrWhiteSpace(request.Ticket) ||
            request.Ticket.Length > 2048) return null;
        var url = server.TrimEnd('/') + "/serviceValidate?service=" + Uri.EscapeDataString(request.Service) +
            "&ticket=" + Uri.EscapeDataString(request.Ticket);
        using var response = await _client.GetAsync(url, cancellationToken);
        if (!response.IsSuccessStatusCode) return null;
        using var content = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var reader = XmlReader.Create(content, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 65536
        });
        XNamespace cas = "http://www.yale.edu/tp/cas";
        var root = XElement.Load(reader);
        var subject = root.Element(cas + "authenticationSuccess")?.Element(cas + "user")?.Value;
        if (root.Name != cas + "serviceResponse" || root.Elements().Count() != 1 || subject == null) return null;
        return await _service.AuthenticateAsync(new SignInRequest
        {
            ProviderCode = "cas:" + server, ExternalId = subject, LinkUserId = request.LinkUserId, IsRegistration = false
        }, cancellationToken);
    }

    /// <summary>通过加密目录连接验证账号密码，按目录对象标识登录或绑定。</summary>
    /// <param name="request">目录凭据和可选绑定用户。</param>
    /// <param name="cancellationToken">请求取消信号。</param>
    /// <returns>验证通过后的个人会话，凭据无效时为空。</returns>
    public async Task<PersonalSession?> VerifyAsync(DirectoryRequest request, CancellationToken cancellationToken)
    {
        var login = request.Credentials;
        if (_options.LdapHost is null || string.IsNullOrWhiteSpace(login.Password) || login.Password.Length > 512 ||
            !Regex.IsMatch(login.Username, @"\A[A-Za-z0-9._-]{1,100}\z")) return null;
        var upn = login.Username + "@" + _options.LdapDomain;
        using var connection = new LdapConnection(new LdapDirectoryIdentifier(_options.LdapHost, 636),
            new NetworkCredential(upn, login.Password), AuthType.Basic) { Timeout = TimeSpan.FromSeconds(5) };
        connection.SessionOptions.ProtocolVersion = 3;
        connection.SessionOptions.SecureSocketLayer = true;
        connection.SessionOptions.ReferralChasing = ReferralChasingOptions.None;
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            connection.Bind();
            var query = new SearchRequest(_options.LdapBase, "(&(objectClass=user)(userPrincipalName=" +
                upn + "))", SearchScope.Subtree, "objectGUID") { SizeLimit = 2 };
            var result = (SearchResponse)connection.SendRequest(query);
            if (result.Entries.Count != 1 || result.Entries[0].Attributes["objectGUID"]?[0] is not byte[] { Length: 16 } id)
                return null;
            return await _service.AuthenticateAsync(new SignInRequest
            {
                ProviderCode = "ldap:" + _options.LdapDomain, ExternalId = new Guid(id).ToString(),
                LinkUserId = request.LinkUserId, IsRegistration = false
            }, cancellationToken);
        }
        catch (LdapException ex) when (ex.ErrorCode == 49) { return null; }
    }
}
