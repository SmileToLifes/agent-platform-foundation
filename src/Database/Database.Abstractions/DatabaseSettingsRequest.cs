using Microsoft.Extensions.Configuration;

namespace Database.Abstractions;

/// <summary>模块数据库设置的查找参数。</summary>
public sealed class DatabaseSettingsRequest
{
    /// <summary>平台配置源。</summary>
    public required IConfiguration Configuration { get; init; }

    /// <summary>模块名称。</summary>
    public required string Module { get; init; }
}
