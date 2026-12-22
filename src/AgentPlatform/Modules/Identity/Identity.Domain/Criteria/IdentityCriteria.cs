namespace Identity.Domain.Criteria;

/// <summary>身份查询条件。</summary>
public sealed class IdentityCriteria
{
    /// <summary>身份源。</summary>
    public required string ProviderCode { get; init; }
    /// <summary>外部标识。</summary>
    public required string ExternalId { get; init; }
}
