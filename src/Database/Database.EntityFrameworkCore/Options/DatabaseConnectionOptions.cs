using Microsoft.EntityFrameworkCore;

namespace Database.EntityFrameworkCore.Options;

/// <summary>数据库驱动的连接配置，禁止记录连接串。</summary>
public sealed class DatabaseConnectionOptions
{
    /// <summary>框架配置构建器。</summary>
    public required DbContextOptionsBuilder Builder { get; init; }

    /// <summary>连接串，未设置时为空。</summary>
    public string? ConnectionString { get; init; }

    /// <summary>命令超时秒数。</summary>
    public required int CommandTimeout { get; init; }
}
