namespace Identity.Application.Contracts.Requests;

/// <summary>CAS 回调验证。</summary>
public sealed class CasRequest
{
    /// <summary>单次票据。</summary>
    public required string Ticket { get; init; }
    /// <summary>已校验的回调地址。</summary>
    public required string Service { get; init; }
    /// <summary>近期登录用户。</summary>
    public Guid? LinkUserId { get; init; }
}
