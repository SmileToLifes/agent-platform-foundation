namespace ModelGateway.Application.Contracts.Dtos;

/// <summary>已完成的一次工具交互。</summary>
public sealed class ToolExchangeDto
{
    /// <summary>模型关联工具请求和响应的标识。</summary>
    public required string CallId { get; init; }

    /// <summary>候选工具别名。</summary>
    public required string Name { get; init; }

    /// <summary>经授权返回给模型的文本。</summary>
    public required string Result { get; init; }
}
