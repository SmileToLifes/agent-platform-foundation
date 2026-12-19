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
        '</PropertyGroup></Project>', encoding="utf-8")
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
    result = subprocess.run(["dotnet", "build", "-c", "Release"], cwd=root, stdout=subprocess.PIPE,
                            stderr=subprocess.STDOUT, encoding="utf-8", errors="replace")
    expected = {f"AP{i:03}" for i in range(1, 13)}
    missing = expected - set(re.findall(r"error (AP[0-9]{3})", result.stdout))
    if not result.returncode or missing:
        print(result.stdout)
        raise SystemExit(f"缺少诊断 {sorted(missing)}")
    print("AP001 至 AP012 违规样例均被拒绝。")
