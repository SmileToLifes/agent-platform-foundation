"""临时创建违规项目，验证仓库级编译检查真实加载且逐个产生错误。"""

from pathlib import Path
import re
import subprocess
import tempfile

# 只在仓库内生成独立临时项目以继承 Directory.Build.targets，退出后自动清理。
with tempfile.TemporaryDirectory(dir=Path(__file__).resolve().parent) as directory:
    root = Path(directory)
    (root / "Probe.csproj").write_text(
        '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>net10.0</TargetFramework>'
        '</PropertyGroup><ItemGroup><FrameworkReference Include="Microsoft.AspNetCore.App" /></ItemGroup></Project>', encoding="utf-8")
    (root / "Bad.cs").write_text("""
using System.Threading.Tasks;
public record BadArgs(string Id);
public class BadRequest(int id)
{
    public int Value { get; set; }
    public Task<(int, int)> Run(string name, int count) => throw new System.Exception();
    public void Load(string name) { }
}
""", encoding="utf-8")
    # 模拟文件放错目录、服务漏写后缀与配对接口。
    services = root / "AgentPlatform/Modules/Probe/Probe.Application/Services"
    services.mkdir(parents=True)
    (services / "ProbeService.cs").write_text("""
namespace Probe.Application;
/// <summary>故意使用错误命名空间和服务名称。</summary>
public sealed class ProbeService { }
""", encoding="utf-8")
    # 故意违规的控制器和路由，确保控制器分层检查已启用。
    (root / "BadHttp.cs").write_text("""
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
public interface ITestRepository { }
public interface ITestDomainService { }
public class BadApi : ControllerBase
{
    public BadApi(ITestRepository store, ITestDomainService service) { }
    public void Save(string name) { }
}
public static class BadRoutes
{
    public static void Register(IEndpointRouteBuilder routes) => routes.MapPost("/bad", () => "bad");
}
""", encoding="utf-8")
    # 配置类型放错目录、缺少后缀及启动校验。
    (root / "BadOptions.cs").write_text("""
using Microsoft.Extensions.DependencyInjection;
public class BadOptions { }
public class BadSettings { }
public static class Misconfigured
{
    public static void Register(IServiceCollection services) =>
        services.AddOptions<BadSettings>().BindConfiguration("Probe");
}
""", encoding="utf-8")
    result = subprocess.run(["dotnet", "build", "-c", "Release"], cwd=root, stdout=subprocess.PIPE,
                            stderr=subprocess.STDOUT, encoding="utf-8", errors="replace")
    expected = {f"AP{i:03}" for i in range(1, 25)} | {"AP028"}
    missing = expected - set(re.findall(r"error (AP[0-9]{3})", result.stdout))
    if not result.returncode or missing:
        print(result.stdout)
        raise SystemExit(f"缺少诊断 {sorted(missing)}")
    print("AP001 至 AP024 和 AP028 违规样例均被拒绝。")
