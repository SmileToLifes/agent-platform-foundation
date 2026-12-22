using Identity.Application.Contracts.Requests;
using Identity.Application.Contracts.Sessions;

namespace Identity.Application.Contracts.Gateways;

/// <summary>外部人员凭据验证边界。</summary>
public interface ILoginGateway
{
    /// <summary>验证CAS 票据并登录或绑定。</summary>
    /// <param name="request">已限定来源的验证请求。</param>
    /// <param name="cancellationToken">请求取消信号。</param>
    /// <returns>成功后的会话或空。</returns>
    Task<PersonalSession?> VerifyAsync(CasRequest request, CancellationToken cancellationToken);
    /// <summary>验证目录凭据并登录或绑定。</summary>
    /// <param name="request">已限定来源的验证请求。</param>
    /// <param name="cancellationToken">请求取消信号。</param>
    /// <returns>成功后的会话或空。</returns>
    Task<PersonalSession?> VerifyAsync(DirectoryRequest request, CancellationToken cancellationToken);
}
