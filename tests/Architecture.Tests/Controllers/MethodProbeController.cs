using BuildingBlocks.AspNetCore.Controllers;
using Microsoft.AspNetCore.Mvc;

namespace Architecture.Tests.Controllers;

/// <summary>仅测试宿主加载的同路径写操作，用于验证受限部署消歧。</summary>
[Route("method-probe")]
public sealed class MethodProbeController : ApiControllerBase
{
    /// <summary>模拟更新，不写入存储。</summary>
    /// <returns>原始操作标识。</returns>
    [HttpPut]
    public IActionResult Update() => Content("PUT");

    /// <summary>模拟部分更新，不写入存储。</summary>
    /// <returns>原始操作标识。</returns>
    [HttpPatch]
    public IActionResult Patch() => Content("PATCH");

    /// <summary>模拟删除，不写入存储。</summary>
    /// <returns>原始操作标识。</returns>
    [HttpDelete]
    public IActionResult Delete() => Content("DELETE");
}
