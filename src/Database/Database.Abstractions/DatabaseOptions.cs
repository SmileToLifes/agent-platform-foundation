using Microsoft.Extensions.Configuration;

namespace Database.Abstractions;

/// <summary>模块启动时解析的数据库配置，仅保留连接名，避免输出连接凭据。</summary>
/// <param name="Provider">宿主已注册的数据库提供程序名称。</param>
/// <param name="ConnectionStringName">在 ConnectionStrings 配置节中查找连接的键名。</param>
/// <param name="CommandTimeout">数据库命令超时秒数，必须大于零。</param>
/// <param name="Schema">模块声明的数据库模式，省略时使用迁移包约定。</param>
public sealed record DatabaseOptions(string Provider, string ConnectionStringName, int CommandTimeout, string? Schema)
{
    /// <summary>按模块覆盖、平台默认和兼容默认值的优先级逐项解析配置。</summary>
    /// <param name="configuration">包含平台默认值和模块覆盖项的配置源。</param>
    /// <param name="module">用于查找模块级配置的业务模块名。</param>
    /// <returns>经过基础校验的模块数据库配置。</returns>
    /// <exception cref="InvalidOperationException">显式配置为空或命令超时不是正整数。</exception>
    public static DatabaseOptions Resolve(IConfiguration configuration, string module)
    {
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

        if (!int.TryParse(Read("CommandTimeout", "30"), out var timeout) || timeout <= 0)
            throw new InvalidOperationException($"Database setting {module}.CommandTimeout must be positive.");

        return new DatabaseOptions(Read("Provider", "PostgreSql"), Read("ConnectionStringName", "AgentPlatform"),
            timeout, current["Schema"]?.Trim());
    }
}
