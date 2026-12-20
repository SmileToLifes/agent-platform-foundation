namespace BuildingBlocks.AspNetCore.Options;

/// <summary>服务身份展示配置，重启后由存活探针读取。</summary>
public sealed class ServiceOptions
{
    /// <summary>服务配置节点。</summary>
    public const string SectionName = "Service";

    /// <summary>对外公开的服务逻辑名称，禁止包含凭据。</summary>
    public string Name { get; init; } = string.Empty;
}
