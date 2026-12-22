"""从仓库约定格式的 PostgreSQL 基线和 EF 快照生成结构介绍，未知格式必须人工核对。"""

import argparse
import re
from datetime import datetime
from pathlib import Path

# 当前脚本所在目录以及正式 PostgreSQL 迁移目录。
ROOT = Path(__file__).resolve().parent
MIGRATIONS = ROOT.parents[1] / "src/Migrations/PostgreSql"
OUTPUT = ROOT / "结构介绍.md"

# EF 快照只包含物理结构，业务含义在此维护，缺失说明时拒绝生成。
DICTIONARY_FIELDS = {
    "id": "应用生成的 UUIDv7 主键", "workspace_id": "所属工作空间",
    "code": "不可修改的字典或字典项编码", "name": "显示名称",
    "description": "业务含义", "is_enabled": "本级是否启用，子项同时受父级约束",
    "row_version": "乐观锁版本，每次更新递增", "created_at": "创建时间", "updated_at": "修改时间",
    "created_by": "创建人", "updated_by": "最近修改人",
}

MEANINGS = {
    "iam.user_account": ("平台账户。", {"id":"用户标识","is_enabled":"允许登录"}),
    "iam.workspace": ("个人空间。", {"id":"空间标识","owner_id":"个人空间所有者"}),
    "iam.user_identity": ("已验证的登录身份。", {"id":"绑定标识","user_id":"平台用户","provider_code":"身份源实例","external_id":"稳定外部标识","password_hash":"仅本地账号有密码摘要"}),
    "iam.outbox": ("身份审计发件箱。", {"id":"事件编号","workspace_id":"空间标识","user_id":"操作账号","action":"操作类型","created_at":"发生时间UTC"}),
    "dictionaries.dictionary_definition": ("业务字典定义，工作空间内编码唯一，停用保留历史。", DICTIONARY_FIELDS),
    "dictionaries.dictionary_item": ("字典项，同工作空间及父级下编码唯一，按排序和编码读取。", {
        **DICTIONARY_FIELDS, "dictionary_id": "与 workspace_id 共同外键引用字典定义，限制删除",
        "sort_order": "非负显示顺序，较小者在前",
    }),
    "dictionaries.outbox": ("字典事务内审计事件，与业务记录一起提交。", {
        "id": "事件 UUIDv7", "workspace_id": "所属工作空间", "actor_id": "操作主体",
        "created_at": "创建时间", "published_at": "投递时间，空值表示待投递", "payload": "变更前后内容及稳定编码",
    }),
    "agent.agent_info": ("智能体主记录，按工作空间隔离，支持软删除和乐观并发。", {
        "id": "智能体唯一标识", "workspace_id": "所属工作空间", "owner_id": "负责人标识",
        "code": "空间内有效智能体的唯一编码", "name": "智能体显示名称",
        "description": "智能体用途说明", "status": "智能体当前业务状态",
        "row_version": "乐观并发版本号", "created_at": "创建时间", "updated_at": "最近更新时间",
        "deleted_at": "软删除时间，空值表示未删除",
    }),
    "model_gateway.model_call": ("模型调用用量明细，每轮请求一条，按工作空间和调用 ID 去重。", {
        "workspace_id": "所属工作空间", "call_id": "本次模型调用标识，重复上报沿用原值",
        "execution_id": "所属运行实例", "agent_id": "智能体标识", "agent_name": "调用时智能体名称",
        "agent_version_id": "执行时绑定的智能体版本", "node_id": "版本内的大模型节点路径",
        "node_name": "调用时节点名称", "model_id": "模型标识", "model_name": "调用时模型名称",
        "model_revision_id": "实际绑定的模型修订标识", "started_at": "模型请求开始时间",
        "success": "请求是否成功，失败或取消为假", "input_tokens": "输入 Token 数，空值为未知",
        "output_tokens": "输出 Token 数，空值为未知", "total_tokens": "供应商总 Token 数，缺失时由完整的输入与输出相加，无法计算时为空",
    }),
}

# 固定存储宽度与无声明长度的可变类型分开标注。
WIDTH = {"uuid": "16 字节", "integer": "4 字节", "bigint": "8 字节", "boolean": "1 字节",
         "timestamptz": "8 字节", "text": "未限定", "jsonb": "未限定"}


def field(name, sql_type, meaning, notes):
    """按 PostgreSQL 类型区分字符数、精度、小数位和固定字节数。"""
    kind, _, args = sql_type.partition("(")
    args = args.rstrip(")")
    if kind in ("varchar", "char"):
        width = f"{args} 字符" if args else "未限定"
    elif kind == "numeric":
        precision, scale = args.split(",")
        width = f"精度 {precision}，小数 {scale} 位"
    else:
        width = WIDTH[kind]
    if kind == "timestamptz":
        notes.append("按 UTC 读写")
    if not meaning.strip():
        raise ValueError(f"{name} 缺少含义")
    return f"| `{name}` | `{kind}` | {width} | {meaning} | {'，'.join(notes)} |"


def table(name, meaning, rows):
    """生成一张表的中文说明和逐字段字典。"""
    if not rows:
        raise ValueError(f"{name} 未解析到字段")
    return [f"### `{name}`", "", meaning, "", "| 字段名称 | 类型 | 长度 / 精度 | 含义 | 注释 |",
            "| --- | --- | --- | --- | --- |", *rows, ""]


def current_schema():
    """读取当前 EF 快照中的列、主键、可空性和默认值。"""
    result = ["## 当前后端 · agent_platform", "", "按模块分别执行 EF 迁移。默认 Schema 如下，系统迁移历史表不属于业务表。", ""]
    seen = set()
    for path in sorted(MIGRATIONS.glob("*/Migrations/*ModelSnapshot.cs")):
        source = path.read_text(encoding="utf-8-sig")
        for block in source.split("modelBuilder.Entity(")[1:]:
            # 复合外键会生成单独的关系配置块，不重复输出列。
            if "b.HasOne(" in block and "b.Property<" not in block:
                continue
            name, schema = re.search(r'b\.ToTable\("(\w+)", "(\w+)"[),]', block).groups()
            key = f"{schema}.{name}"
            title, descriptions = MEANINGS[key]
            seen.add(key)
            keys = re.search(r'b\.HasKey\((.*?)\)', block)[1]
            rows = []
            for prop in block.split("b.Property<")[1:]:
                clr, member = re.match(r'([^>]+)>\("(\w+)"\)', prop).groups()
                prop = prop.split(";")[0]
                column = re.search(r'HasColumnName\("(\w+)"\)', prop)[1]
                sql = re.search(r'HasColumnType\("([^"]+)"\)', prop)[1]
                sql = sql.replace("character varying", "varchar").replace("timestamp with time zone", "timestamptz")
                nullable = clr.endswith("?") or (clr == "string" and ".IsRequired()" not in prop)
                notes = ["可空" if nullable else "非空"]
                if f'"{member}"' in keys:
                    notes.append("主键成员")
                default = re.search(r'\.HasDefaultValue(?:Sql)?\((.*)\)$', prop, re.M)
                if default:
                    notes.append("默认 " + default[1].strip('"').removesuffix("L"))
                rows.append(field(column, sql, descriptions[column], notes))
            if len(rows) != len(descriptions):
                raise ValueError(f"请核对 {key} 的字段说明")
            result += table(key, title, rows)
            result += [f"[查看 EF 快照](../../{path.relative_to(ROOT.parents[1]).as_posix()})", ""]
    if seen != set(MEANINGS):
        raise ValueError("请核对 EF 快照和表说明")
    return result


def baseline(path):
    """读取基线的一行一列定义，保留原约束和表级说明。"""
    sql = path.read_text(encoding="utf-8-sig")
    db = re.search(r"目标库 (\w+)", sql)[1]
    result = [f"## 历史基线 · {db}", "", f"[{path.name}]({path.name})", ""]
    if db == "postgres":
        return result + ["初始化三个数据库及各自的登录角色和权限，无业务表。", ""]
    tables = re.findall(r"^-- ([^\n]+)\nCREATE TABLE IF NOT EXISTS ([\w.]+) \(\n(.*?)^\);", sql, re.M | re.S)
    if not tables or len(tables) != len(re.findall(r"^CREATE TABLE ", sql, re.M)):
        raise ValueError(f"请核对 {path.name} 的建表格式或表注释")
    for title, name, body in tables:
        rows, constraints = [], []
        for line in body.strip().splitlines():
            definition, _, meaning = line.strip().partition(" -- ")
            definition = definition.rstrip(",")
            if definition.startswith(("PRIMARY KEY", "UNIQUE", "CONSTRAINT", "FOREIGN KEY", "CHECK")):
                constraints.append(definition)
                continue
            column, sql_type, *rest = definition.split(maxsplit=2)
            rules = rest[0] if rest else ""
            primary = re.search(r"^    PRIMARY KEY \((.+)\)", body, re.M)
            if primary and column in primary[1].split(", "):
                rules = (rules + " 主键成员").strip()
            notes = [] if "NOT NULL" in rules or "PRIMARY KEY" in rules or "主键成员" in rules else ["可空"]
            if rules:
                notes.append(f"`{rules.strip()}`")
            rows.append(field(column, sql_type, meaning, notes))
        result += table(name, title, rows)
        result += [f"- 表级约束 `{rule}`" for rule in constraints]
        if constraints:
            result.append("")
    return result


def main():
    """默认重建文档，检查模式只比较内容，不写入文件。"""
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("--check", action="store_true", help="文档过期时返回非零退出码")
    args = cli.parse_args()
    lines = ["# 数据库结构介绍", "", "由 [generate_dictionary.py](generate_dictionary.py) 生成。更新方法见 [SQL 维护说明](README.md)。",
             "", "当前后端以 EF 快照为准。历史基线单独列出，同名表须结合数据库和来源区分。长度列中“未限定”表示未声明业务长度上限。索引及后置外键请查阅对应源文件。", ""]
    sections = [current_schema()]
    for path in sorted(ROOT.rglob("*.sql")):
        if not re.fullmatch(r"[0-9]{14}-[0-9]{2}-[a-z0-9]+(?:-[a-z0-9]+)*\.sql", path.name):
            raise ValueError(f"SQL 文件名不符合规范 {path.name}")
        datetime.strptime(path.name[:14], "%Y%m%d%H%M%S")
        source = path.read_text(encoding="utf-8-sig")
        if not re.match(r"^-- [^\n]*[\u4e00-\u9fff]", source):
            raise ValueError(f"SQL 缺少中文用途说明 {path.name}")
        if path.parent == ROOT:
            sections.append(baseline(path))
        else:
            lines.append(f"- [{path.name}]({path.relative_to(ROOT).as_posix()}) · {source.splitlines()[0][3:]}")
    for section in sections:
        lines.append(f"- {section[0][3:]} · {sum(s.startswith('### ') for s in section)} 张表，{sum(s.startswith('| `') for s in section)} 个字段")
    lines.append("")
    for section in sections:
        lines.extend(section)
    content = "\n".join(lines)
    if args.check:
        if OUTPUT.read_text(encoding="utf8") != content:
            raise SystemExit("结构介绍已过期，请重新生成并审核差异")
    else:
        OUTPUT.write_text(content, encoding="utf8")


if __name__ == "__main__":
    main()
