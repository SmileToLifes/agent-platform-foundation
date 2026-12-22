using Identity.Application.Contracts.Sessions;
using Identity.Application.Contracts.Requests;

namespace Identity.Application.Contracts.IServices;

/// <summary>登录与主动绑定入口，仅接受内部验证过的身份。</summary>
public interface IIdentityAppService
{
    /// <summary>核验本地密码或接收已核实的外部身份。</summary>
    /// <param name="request">可信适配器建立的请求。</param>
    /// <param name="cancellationToken">取消信号。</param>
    /// <returns>成功时的个人空间或空。</returns>
    Task<PersonalSession?> AuthenticateAsync(SignInRequest request, CancellationToken cancellationToken);

    /// <summary>复核账号状态和空间归属。</summary>
    /// <param name="session">受保护的会话。</param>
    /// <param name="cancellationToken">取消信号。</param>
    /// <returns>是否仍有效。</returns>
    Task<bool> IsActiveAsync(PersonalSession session, CancellationToken cancellationToken);
}
