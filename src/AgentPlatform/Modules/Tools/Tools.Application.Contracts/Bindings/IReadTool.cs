using Tools.Application.Contracts.Definitions;
using Tools.Application.Contracts.Scopes;

namespace Tools.Application.Contracts.Bindings;

/// <summary>宿主构造的受控调用绑定，不向模型暴露执行委托。</summary>
public interface IReadTool
{
    /// <summary>绑定到当前服务的不可变修订。</summary>
    ToolDefinition Definition { get; }

    /// <summary>调用当前主体范围内的无参只读能力。</summary>
    /// <param name="scope">经过平台校验的执行身份。</param>
    /// <param name="cancellationToken">调用取消信号。</param>
    /// <returns>允许返回给模型的文本。</returns>
    Task<string> InvokeAsync(ExecutionScope scope, CancellationToken cancellationToken);
}
