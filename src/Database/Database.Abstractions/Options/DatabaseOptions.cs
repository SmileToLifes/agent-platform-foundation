using Database.Abstractions.Constants;
using Microsoft.Extensions.Configuration;

namespace Database.Abstractions.Options;

/// <summary>模块启动时解析的数据库配置，仅保留连接名，避免输出连接凭据。</summary>
public sealed record DatabaseOptions
{
    /// <summary>宿主已注册的数据库提供程序名称。</summary>
    public required string Provider { get; init; }

    /// <summary>在 ConnectionStrings 配置节中查找连接的键名。</summary>
    public required string ConnectionStringName { get; init; }

    /// <summary>数据库命令超时秒数，必须大于零。</summary>
    public required int CommandTimeout { get; init; }

    /// <summary>模块声明的数据库模式，省略时使用迁移包约定。</summary>
    public string? Schema { get; init; }

    /// <summary>按模块覆盖、平台默认和兼容默认值的优先级逐项解析配置。</summary>
    /// <param name="request">配置源和模块名。</param>
    /// <returns>经过基础校验的模块数据库配置。</returns>
    /// <exception cref="InvalidOperationException">显式配置为空或命令超时不是正整数。</exception>
    public static DatabaseOptions Resolve(DatabaseSettingsRequest request)
    {
        var configuration = request.Configuration;
        var module = request.Module;
        var defaults = configuration.GetSection("Database:Default");
        var current = configuration.GetSection($"Database:Modules:{module}");
        // 仅缺失的键允许继承，显式空值视为配置错误。
        string Read(string key, string fallback)
        {
            var value = current[key] ?? defaults[key] ?? fallback;
            if (string.IsNullOrWhiteSpace(value))
                throw new InvalidOperationException($"Database setting {module}.{key} cannot be empty.");
            return value.Trim();
        }

        if (!int.TryParse(Read(nameof(CommandTimeout), "30"), out var timeout) || timeout <= 0)
            throw new InvalidOperationException($"Database setting {module}.CommandTimeout must be positive.");

        return new DatabaseOptions
        {
            Provider = Read(nameof(Provider), DatabaseProviders.PostgreSql),
            ConnectionStringName = Read(nameof(ConnectionStringName), "AgentPlatform"),
            CommandTimeout = timeout,
            Schema = current[nameof(Schema)]?.Trim()
        };
    }
}
