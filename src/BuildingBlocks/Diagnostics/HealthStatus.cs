namespace AgentPlatform.BuildingBlocks.Diagnostics;

public sealed record HealthStatus(
    string Service,
    string Status,
    DateTimeOffset UtcTime,
    string Version);
