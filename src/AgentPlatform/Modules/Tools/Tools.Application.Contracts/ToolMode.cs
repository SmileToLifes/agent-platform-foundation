using System.Collections.Immutable;

namespace Tools.Application.Contracts;

/// <summary>智能体发布时选定的工具绑定方式。</summary>
public enum ToolMode
{
    /// <summary>仅使用指定修订。</summary>
    Manual,
    /// <summary>仅按许可分类和关键词发现工具。</summary>
    Automatic,
    /// <summary>优先保留固定工具，再按相关性补充候选。</summary>
    Hybrid
}
