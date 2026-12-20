using ModelGateway.Application.Contracts.Requests;

namespace ModelGateway.Application.Contracts.IServices;

/// <summary>持久化模型调用事实，不含提示词、输出正文及凭据。</summary>
public interface IUsageRecordingAppService
{
    /// <summary>按工作空间和调用 ID 幂等保存一次请求的计量结果。</summary>
    /// <param name="request">用量事实写入参数。</param>
    /// <param name="cancellationToken">独立的写入取消信号。</param>
    /// <returns>保存完成的任务。</returns>
    Task RecordAsync(RecordUsageRequest request, CancellationToken cancellationToken);
}
