using Agents.Application.Contracts.Scopes;

namespace Agents.Application.Contracts.Access;

/// <summary>由宿主根据已认证身份和授权结果提供智能体可见范围。</summary>
public interface IAgentReadAccess
{
    /// <summary>当前主体获准读取的范围，无法确认身份或权限时为空。</summary>
    AgentReadScope? Current { get; }
}
