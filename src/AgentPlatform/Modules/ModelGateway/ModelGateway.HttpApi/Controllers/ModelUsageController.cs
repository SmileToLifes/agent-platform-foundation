using BuildingBlocks.AspNetCore.Api;
using BuildingBlocks.AspNetCore.Controllers;
using Microsoft.AspNetCore.Mvc;
using ModelGateway.Application.Contracts.IServices;
using ModelGateway.Application.Contracts.Requests;
using ModelGateway.Application.Contracts.Results;

namespace ModelGateway.HttpApi.Controllers;

/// <summary>当前工作空间的用量汇总。</summary>
[Route("api/v1/models/usage")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class ModelUsageController : ApiControllerBase
{
    /// <summary>按工作空间权限查询用量。</summary>
    private readonly IUsageReportAppService _reports;

    /// <summary>绑定报表查询。</summary>
    /// <param name="reports">报表应用服务。</param>
    public ModelUsageController(IUsageReportAppService reports) => _reports = reports;

    /// <summary>按 UTC 日期及模型和智能体筛选用量，无权返回 403，日期超限返回 400。</summary>
    /// <param name="request">报表筛选参数。</param>
    /// <param name="cancellationToken">请求取消信号。</param>
    /// <returns>用量报告或稳定错误码。</returns>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<UsageReportResult>>> QueryAsync(
        [FromQuery] UsageReportRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _reports.QueryAsync(request, cancellationToken);
            if (result is null)
                return StatusCode(403, new ApiResponse<UsageReportResult>
                {
                    Code = 40301, Message = "无用量查看权限", RequestId = RequestId
                });
            return Success(result);
        }
        catch (ArgumentOutOfRangeException ex) when (ex.ParamName == nameof(UsageReportRequest.Through))
        {
            return BadRequest(new ApiResponse<UsageReportResult>
            {
                Code = 40001, Message = "请选择有效的日期范围，最多 366 天", RequestId = RequestId
            });
        }
    }
}
