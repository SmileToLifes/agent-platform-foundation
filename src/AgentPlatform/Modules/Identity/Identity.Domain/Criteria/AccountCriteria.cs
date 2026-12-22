namespace Identity.Domain.Criteria;

/// <summary>会话账号查询。</summary>
public sealed class AccountCriteria
{
    /// <summary>账号标识。</summary>
    public required Guid UserId { get; init; }
}
