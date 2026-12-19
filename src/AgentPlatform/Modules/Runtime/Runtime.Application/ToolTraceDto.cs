using ModelGateway.Application.Contracts;
using Tools.Application.Contracts;

namespace Runtime.Application;

/// <summary>调用轨迹只保留工具版本与关联标识，避免将明文结果写入日志。</summary>
public sealed class ToolTraceDto
{
    /// <summary>本地工具别名。</summary>
    public required string Name { get; init; }

    /// <summary>实际使用的工具修订。</summary>
    public required string Revision { get; init; }

    /// <summary>模型调用标识。</summary>
    public required string CallId { get; init; }
}
