namespace ModelGateway.Application.Contracts.Dtos;

/// <summary>模型可见的无参工具，隐藏端点、凭据和调用实现。</summary>
public sealed class ModelToolDto
{
    /// <summary>当前执行中的唯一别名。</summary>
    public required string Name { get; init; }

    /// <summary>平台审核后的用途描述。</summary>
    public required string Description { get; init; }
}
