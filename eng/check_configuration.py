"""检查宿主和示例配置。诊断只输出键路径，不输出配置值。"""
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]

def option_values(relative):
    """直接从常量定义读取技术选项，避免检查器另存一套值。"""
    source = (ROOT / relative).read_text(encoding="utf-8-sig")
    values = re.findall(r'public const string \w+\s*=\s*"([^"]+)"', source)
    if not values:
        raise ValueError(f"{relative} 缺少技术选项常量")
    return values


CHOICES = {
    "Api:HttpMethodMode": option_values("src/BuildingBlocks/BuildingBlocks.AspNetCore/Constants/HttpMethodModes.cs"),
    "Database:Default:Provider": option_values("src/Database/Database.Abstractions/Constants/DatabaseProviders.cs"),
    "Logging:LogLevel": ("Trace", "Debug", "Information", "Warning", "Error", "Critical", "None"),
}
SECRET = re.compile(r"(password|passwd|pwd|secret|apikey|token|privatekey|connectionstring)$", re.I)
KEY = re.compile(r'^\s*("(?:[^"\\]|\\.)*")\s*:')


def inspect_settings(source, guide):
    """按 JSON 中的字段顺序匹配上一行的中文说明，避免不同节点的同名键串用注释。"""
    lines = source.splitlines()
    data = json.loads("\n".join("" if s.lstrip().startswith("//") else s for s in lines))
    comments = iter((json.loads(m[1]), lines[i - 1].strip() if i else "")
                    for i, line in enumerate(lines) if (m := KEY.match(line)))

    def visit(node, prefix="", parent=""):
        for key, value in node.items():
            path = prefix + key
            name, comment = next(comments, (None, ""))
            if name != key or not comment.startswith("//") or not re.search(r"[\u4e00-\u9fff]", comment):
                yield f"AP026 {path} 每行一个键，上一行须有中文说明"
            if isinstance(value, dict):
                yield from visit(value, path + ":", comment)
                continue
            if "默认" not in comment:
                yield f"AP027 {path} 缺少默认值说明"
            options = CHOICES.get(path) or CHOICES.get(prefix.rstrip(":"))
            if options:
                description = parent + comment
                if ("可选" not in description or any(v not in description for v in options)
                        or str(value).casefold() not in {v.casefold() for v in options}):
                    yield f"AP027 {path} 选项说明不全或配置值不受支持"
            if "重启" not in comment:
                yield f"AP029 {path} 缺少重启说明"
            if value and (SECRET.search(re.sub("[-_]", "", key))
                          or path.lower().startswith("connectionstrings:")
                          or re.search(r"(?:password|pwd)\s*=", str(value), re.I)):
                yield f"AP030 {path} 禁止提交敏感配置值"
            if f"`{path}`" not in guide:
                yield f"AP031 {path} 配置说明未登记"

    yield from visit(data)
    if next(comments, None):
        yield "AP026 配置键重复或布局不符合规范"


def check():
    """检查生产代码中的自定义技术选项，以及纳入版本控制的配置目录。"""
    guide = (ROOT / "docs/04-配置说明.md").read_text(encoding="utf-8-sig")
    literals = {v for key, values in CHOICES.items() if not key.startswith("Logging:") for v in values}
    for folder in ("src", "examples/configuration"):
        for file in (ROOT / folder).rglob("*"):
            path = file.relative_to(ROOT)
            if {"bin", "obj", "node_modules"}.intersection(path.parts):
                continue
            if file.match("appsettings*.json"):
                try:
                    for error in inspect_settings(file.read_text(encoding="utf-8-sig"), guide):
                        yield f"{path} {error}"
                except (ValueError, AttributeError):
                    yield f"{path} AP026 配置需要有效的 JSON 对象和独立行注释"
            if file.suffix == ".cs" and file.parent.name != "Constants" and "Migrations" not in path.parts:
                for i, line in enumerate(file.read_text(encoding="utf-8-sig").splitlines(), 1):
                    if not line.lstrip().startswith("//") and any(f'"{v}"' in line for v in literals):
                        yield f"{path}:{i} AP025 请引用 Constants 中的配置常量"


if __name__ == "__main__":
    failures = list(check())
    if failures:
        sys.exit("\n".join(failures))
    print("配置选项、中文注释、敏感键和配置文档检查通过。")
